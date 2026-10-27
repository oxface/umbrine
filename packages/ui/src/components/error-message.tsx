export function ErrorMessage({ error }: { error: Error | null }) {
  return error ? (
    <p className="my-3 text-sm text-destructive" role="alert">
      {error.message}
    </p>
  ) : null;
}
