/** Names an export by its dataset and UTC date, like the server does. */
export function exportFileName(dataset: string, exportedAt = new Date()) {
  return `umbrine-${dataset}-${exportedAt.toISOString().slice(0, 10)}.csv`;
}

/** Offers content that the application already received as a browser download. */
export function saveFile(content: Blob, name: string) {
  const address = URL.createObjectURL(content);
  const link = document.createElement('a');
  link.href = address;
  link.download = name;
  link.click();

  // The browser still reads the address after the click returns.
  setTimeout(() => URL.revokeObjectURL(address), 60_000);
}
