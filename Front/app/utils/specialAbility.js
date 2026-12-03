export function formatSpecialAbilityDescription(description, ability) {
  if (!description) return ''

  return String(description)
    .replace(/\{X\}|\[X\]|\bX\b/gi, () => String(ability?.valueX ?? ''))
    .replace(/\{Y\}|\[Y\]|\bY\b/gi, () => String(ability?.valueY ?? ''))
}
