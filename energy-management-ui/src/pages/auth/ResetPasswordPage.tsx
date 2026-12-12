import { useState, type FormEvent } from "react";
import { Link, useSearchParams } from "react-router-dom";
import { authApi } from "../../api/endpoints";
import { Banner, Field, Spinner } from "../../components/ui";
import { AuthShell } from "./AuthShell";

export function ResetPasswordPage() {
  const [params] = useSearchParams();
  const token = params.get("token") ?? "";
  const [password, setPassword] = useState("");
  const [confirm, setConfirm] = useState("");
  const [done, setDone] = useState(false);
  const [error, setError] = useState<string | null>(token ? null : "This link is incomplete. Request a new one.");
  const [busy, setBusy] = useState(false);

  async function submit(e: FormEvent) {
    e.preventDefault();
    if (password !== confirm) {
      setError("The passwords do not match.");
      return;
    }
    setBusy(true);
    setError(null);
    try {
      await authApi.resetPassword(token, password);
      setDone(true);
    } catch (err) {
      setError((err as Error).message);
    } finally {
      setBusy(false);
    }
  }

  return (
    <AuthShell title="Choose a new password" footer={<Link to="/login" className="font-medium text-brand-700 hover:underline">Back to sign in</Link>}>
      {done ? (
        <Banner kind="success">Your password was changed. <Link to="/login" className="font-medium underline">Sign in</Link> with the new one.</Banner>
      ) : (
        <form onSubmit={submit} className="space-y-4">
          {error && <Banner>{error}</Banner>}
          <Field label="New password" hint="At least 8 characters, with letters and at least one digit.">
            <input className="input" type="password" autoComplete="new-password" required value={password} onChange={(e) => setPassword(e.target.value)} />
          </Field>
          <Field label="Repeat new password">
            <input className="input" type="password" autoComplete="new-password" required value={confirm} onChange={(e) => setConfirm(e.target.value)} />
          </Field>
          <button className="btn-primary w-full py-2.5" disabled={busy || !token}>{busy && <Spinner className="h-4 w-4 text-white" />} Change password</button>
        </form>
      )}
    </AuthShell>
  );
}
