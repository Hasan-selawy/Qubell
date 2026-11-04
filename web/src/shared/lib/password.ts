const groups = ["abcdefghjkmnpqrstuvwxyz", "ABCDEFGHJKLMNPQRSTUVWXYZ", "23456789", "!@#$%*?-"];

function pick(characters: string): string {
  return characters[crypto.getRandomValues(new Uint32Array(1))[0]! % characters.length]!;
}

/** Satisfies the API password policy: 12+ characters with all four character classes. */
export function generatePassword(length = 16): string {
  const all = groups.join("");
  const characters = [...groups.map(pick), ...Array.from({ length: length - groups.length }, () => pick(all))];
  for (let i = characters.length - 1; i > 0; i--) {
    const j = crypto.getRandomValues(new Uint32Array(1))[0]! % (i + 1);
    [characters[i], characters[j]] = [characters[j]!, characters[i]!];
  }
  return characters.join("");
}
