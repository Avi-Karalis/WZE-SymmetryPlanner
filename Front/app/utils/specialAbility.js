export function formatSpecialAbilityDescription(description, ability) {
  if (!description) return ''

  return String(description)
    .replace(/\[X\]/gi, () => String(ability?.valueX ?? ''))
    .replace(/\[Y\]/gi, () => String(ability?.valueY ?? ''))
}
