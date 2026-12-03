export function formatSpecialAbilityDescription(description, ability) {
  if (!description) return ''

  return String(description)
    .replace(/\{X\}|\[X\]/gi, () => String(ability?.valueX ?? ''))
    .replace(/\{Y\}|\[Y\]/gi, () => String(ability?.valueY ?? ''))
}
