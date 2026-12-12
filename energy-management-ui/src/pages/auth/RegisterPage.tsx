import { useState, type FormEvent } from "react";
import { Link, Navigate, useNavigate } from "react-router-dom";
import { ApiError } from "../../api/client";
import { authApi } from "../../api/endpoints";
import { useAuth } from "../../auth/AuthContext";
import { Banner, Field, Spinner } from "../../components/ui";
import { AuthShell } from "./AuthShell";

export function RegisterPage() {
  const { user, signIn } = useAuth();
  const navigate = useNavigate();
  const [form, setForm] = useState({ fullName: "", email: "", phone: "", password: "", confirm: "" });
  const [error, setError] = useState<string | null>(null);
  const [fieldErrors, setFieldErrors] = useState<Record<string, string[]>>({});
  const [busy, setBusy] = useState(false);

  // After a successful submit the page navigates itself; only redirect users who arrive already signed in.
  if (user && !busy) return <Navigate to="/dashboard" replace />;
  const set = (key: keyof typeof form) => (e: React.ChangeEvent<HTMLInputElement>) => setForm({ ...form, [key]: e.target.value });
  const fieldError = (name: string) => fieldErrors[name]?.[0];

  async function submit(e: FormEvent) {
    e.preventDefault();
    if (form.password !== form.confirm) {
      setError("The passwords do not match.");
      return;
    }
    setBusy(true);
    setError(null);
    setFieldErrors({});
    try {
      const response = await authApi.register({ fullName: form.fullName, email: form.email, phone: form.phone || undefined, password: form.password });
      navigate("/houses", { replace: true, state: { welcome: true } });
      signIn(response);
    } catch (err) {
      setError((err as Error).message);
      if (err instanceof ApiError) setFieldErrors(err.fieldErrors);
    } finally {
      setBusy(false);
    }
  }

  return (
    <AuthShell
      title="Create your account"
      subtitle="Add your home, run a simulation and start saving."
      footer={<>Already registered? <Link to="/login" className="font-medium text-brand-700 hover:underline">Sign in</Link></>}
    >
      <form onSubmit={submit} className="space-y-4">
        {error && <Banner>{error}</Banner>}
        <Field label="Full name" error={fieldError("FullName")}>
          <input className="input" required value={form.fullName} onChange={set("fullName")} />
        </Field>
        <Field label="Email" error={fieldError("Email")}>
          <input className="input" type="email" autoComplete="email" required value={form.email} onChange={set("email")} />
        </Field>
        <Field label="Phone (optional)" error={fieldError("Phone")}>
          <input className="input" type="tel" value={form.phone} onChange={set("phone")} />
        </Field>
        <div className="grid grid-cols-2 gap-3">
          <Field label="Password" error={fieldError("Password")}>
            <input className="input" type="password" autoComplete="new-password" required value={form.password} onChange={set("password")} />
          </Field>
          <Field label="Repeat password">
            <input className="input" type="password" autoComplete="new-password" required value={form.confirm} onChange={set("confirm")} />
          </Field>
        </div>
        <p className="text-xs text-slate-400">At least 8 characters, with letters and at least one digit.</p>
        <button className="btn-primary w-full py-2.5" disabled={busy}>{busy && <Spinner className="h-4 w-4 text-white" />} Create account</button>
      </form>
    </AuthShell>
  );
}
