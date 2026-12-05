"""Yerel İngilizce -> Türkçe çeviri sunucusu.

Model: Helsinki-NLP opus-mt-tc-big-en-tr (CC-BY 4.0), CTranslate2 biçimine çevrilmiş (int8).
Yalnızca bu bilgisayardan erişilir (127.0.0.1). İnternete metin göndermez.

  POST /translate   {"texts": ["...", ...]}  ->  {"translations": ["...", ...]}
  GET  /health      -> {"ok": true}

Çalıştırma: tools/translator/.venv/Scripts/python.exe tools/translator/server.py
"""

import json
import re
import sys
from collections import Counter
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path
from threading import Lock

import ctranslate2
import sentencepiece as spm

HOST, PORT = "127.0.0.1", 5057
MODEL_DIR = Path(__file__).parent / "models" / "opus-mt-tc-big-en-tr"
MAX_TEXTS, MAX_CHARS = 200, 2000

translator = ctranslate2.Translator(str(MODEL_DIR), device="cpu", compute_type="int8")
source = spm.SentencePieceProcessor(model_file=str(MODEL_DIR / "source.spm"))
target = spm.SentencePieceProcessor(model_file=str(MODEL_DIR / "target.spm"))
lock = Lock()

# Modelin bilinen hataları: özel adları çevirmesi ve finans terimlerini karıştırması.
GLOSSARY = [
    (r"\bAntropik\b", "Anthropic"),
    (r"\bstoklar(ı|ın)?\b", lambda m: "hisseler" + {"ı": "i", "ın": "in"}.get(m.group(1) or "", "")),
    (r"\bAçık AI\b", "OpenAI"),
    (r"\bMikro yumuşak\b", "Microsoft"),
]

# Hangi kelimeler sıradan, hangileri özel ad? Gün içinde gelen bütün metinlerden öğrenilir:
# cümle ortasında küçük harfle de yazılan kelime sıradandır; hep büyük harfle yazılan özel addır (Nvidia, DeepSeek).
seen_lower, seen_capital = Counter(), Counter()
WORD = re.compile(r"[A-Za-z][A-Za-z'’\-]*")


def is_title_case(text: str) -> bool:
    words = text.split()
    return len(words) >= 4 and sum(1 for w in words if w[:1].isupper()) / len(words) >= 0.6


def learn(text: str) -> None:
    if is_title_case(text):
        return  # "Stocks Sink In..." kanıt değildir; yalnızca normal cümlelerden öğrenilir
    words = WORD.findall(text)
    for i, w in enumerate(words):
        if i == 0:
            continue  # cümle başı her zaman büyük harf; bilgi taşımaz
        if w.islower():
            seen_lower[w.lower()] += 1
        elif w[0].isupper():
            seen_capital[w.lower()] += 1


def looks_common(word: str) -> bool:
    """Modelin sözlüğüne göre kelime sıradan mı, özel ad mı?

    Sözlükte sık parçaların numarası küçüktür. 'sink' (7778) 'Sink'ten (24778) sık -> sıradan.
    'Nvidia' yalnızca büyük harfle var -> özel ad. 'Stocks' parçalara bölünüyor, 'stocks' tek parça -> sıradan."""
    lower, capital = word.lower(), word
    lower_pieces, capital_pieces = len(source.encode(lower)), len(source.encode(capital))
    if lower_pieces != capital_pieces:
        return lower_pieces < capital_pieces
    lower_id, capital_id = source.piece_to_id("▁" + lower), source.piece_to_id("▁" + capital)
    unk = source.unk_id()
    return lower_id != unk and (capital_id == unk or lower_id < capital_id)


def sentence_case(title: str) -> str:
    """'Stocks Sink in Broad AI Rout' gibi her kelimesi büyük başlıkları cümle düzenine çevirir.

    Model 'Sink'i özel ad sanıp 'Lavabo' diye çeviriyor; küçük harfle 'sink' doğru anlaşılıyor."""
    if not is_title_case(title):
        return title
    words = title.split()

    def fix(i: int, w: str) -> str:
        core = w.strip("\"'‘’“”:,.!?()")
        if i == 0 or not core or not core[0].isupper() or core.isupper() or any(c.isupper() for c in core[1:]):
            return w  # cümle başı, kısaltma (AI, US) ya da DeepSeek gibi iç büyük harfli ad
        key = core.lower()
        if seen_lower[key] or seen_capital[key]:
            common = seen_lower[key] > seen_capital[key]
        else:
            common = looks_common(core)   # hiç görülmemişse modelin sözlüğüne bak
        return w.replace(core, key) if common else w

    return " ".join(fix(i, w) for i, w in enumerate(words))


# Modelin sözlüğünde £, € ve ¥ yok ("⁇" çıkıyor); çeviriden önce kelimeyle yazılır: "£2.5bn" -> "2.5bn pounds".
CURRENCY_WORDS = {"£": "pounds", "€": "euros", "¥": "yen"}
CURRENCY = re.compile(r"([£€¥])\s?(\d[\d.,]*(?:\s?(?:bn|m|k|tn|billion|million|trillion)\b)?)")


def spell_currencies(text: str) -> str:
    text = CURRENCY.sub(lambda m: f"{m.group(2)} {CURRENCY_WORDS[m.group(1)]}", text)
    for symbol, word in CURRENCY_WORDS.items():
        text = text.replace(symbol, word.rstrip("s"))
    return text


def split_sentences(text: str) -> list[str]:
    return [s for s in re.split(r"(?<=[.!?])\s+(?=[A-Z0-9\"“])", text.strip()) if s]


def translate_all(texts: list[str]) -> list[str]:
    for t in texts:
        learn(t)

    # Uzun metinler cümlelere bölünür; model cümle düzeyinde eğitildi.
    pieces, owners = [], []
    for i, t in enumerate(texts):
        for s in split_sentences(t) or [t]:
            pieces.append(sentence_case(spell_currencies(s)))
            owners.append(i)

    tokens = [source.encode(p, out_type=str) + ["</s>"] for p in pieces]
    with lock:
        results = translator.translate_batch(tokens, beam_size=4, max_decoding_length=256, max_batch_size=32)

    out = [[] for _ in texts]
    for owner, result in zip(owners, results):
        out[owner].append(target.decode([t for t in result.hypotheses[0] if t != "</s>"]))

    translations = []
    for parts in out:
        text = " ".join(parts)
        for pattern, replacement in GLOSSARY:
            text = re.sub(pattern, replacement, text)
        translations.append(text)
    return translations


class Handler(BaseHTTPRequestHandler):
    def _send(self, status: int, body: dict) -> None:
        data = json.dumps(body, ensure_ascii=False).encode("utf-8")
        self.send_response(status)
        self.send_header("Content-Type", "application/json; charset=utf-8")
        self.send_header("Content-Length", str(len(data)))
        self.end_headers()
        self.wfile.write(data)

    def do_GET(self) -> None:
        self._send(200, {"ok": True}) if self.path == "/health" else self._send(404, {"error": "not found"})

    def do_POST(self) -> None:
        if self.path != "/translate":
            return self._send(404, {"error": "not found"})
        try:
            length = int(self.headers.get("Content-Length", "0"))
            texts = json.loads(self.rfile.read(length))["texts"]
            if not isinstance(texts, list) or len(texts) > MAX_TEXTS or not all(isinstance(t, str) for t in texts):
                return self._send(400, {"error": f"texts: en çok {MAX_TEXTS} metin"})
            self._send(200, {"translations": translate_all([t[:MAX_CHARS] for t in texts])})
        except (ValueError, KeyError) as error:
            self._send(400, {"error": str(error)})

    def log_message(self, *args) -> None:  # metinler log'a yazılmaz
        pass


if __name__ == "__main__":
    print(f"Çeviri sunucusu: http://{HOST}:{PORT}", flush=True)
    try:
        ThreadingHTTPServer((HOST, PORT), Handler).serve_forever()
    except KeyboardInterrupt:
        sys.exit(0)
