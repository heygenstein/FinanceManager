import { clsx, type ClassValue } from "clsx"
import { twMerge } from "tailwind-merge"

// Tailwind sınıflarını birleştirir; çakışanlarda sonuncuyu tutar: cn("p-2", "p-4") -> "p-4"
export function cn(...inputs: ClassValue[]) {
  return twMerge(clsx(inputs))
}
