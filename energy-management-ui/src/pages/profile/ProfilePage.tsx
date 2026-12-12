import { useEffect, useState, type FormEvent } from "react";
import { useMutation, useQuery } from "@tanstack/react-query";
import { Link } from "react-router-dom";
import { Home, KeyRound, UserRound } from "lucide-react";
import { profileApi } from "../../api/endpoints";
import { Banner, Field, PageHeader, PageLoader, Spinner } from "../../components/ui";
import { useAuth } from "../../auth/AuthContext";
import { useHouse } from "../../layout/HouseContext";
import { fmtDateTime } from "../../lib/format";

export function ProfilePage() {
  const { refresh } = useAuth();
  const { select } = useHouse();
  const profile = useQuery({ queryKey: ["profile"], queryFn: profileApi.get });
  const [form, setForm] = useState({ fullName: "", phone: "", emailNotifications: true });
  const [pw, setPw] = useState({ current: "", next: "", repeat: "" });
  const [saved, setSaved] = useState<string | null>(null);

  useEffect(() => {
    if (profile.data) setForm({ fullName: profile.data.fullName, phone: profile.data.phone ?? "", emailNotifications: profile.data.emailNotifications });
  }, [profile.data]);

  const update = useMutation({
    mutationFn: () => profileApi.update({ fullName: form.fullName.trim(), phone: form.phone.trim() || null, emailNotifications: form.emailNotifications }),
    onSuccess: async () => { setSaved("Profile saved."); await refresh(); profile.refetch(); },
  });
  const changePassword = useMutation({
    mutationFn: () => profileApi.changePassword(pw.current, pw.next),
    onSuccess: () => { setPw({ current: "", next: "", repeat: "" }); setSaved("Password changed."); },
  });

  if (profile.isLoading || !profile.data) return <PageLoader />;
  const p = profile.data;
  const mismatch = pw.repeat.length > 0 && pw.next !== pw.repeat;

  function submitProfile(e: FormEvent) { e.preventDefault(); setSaved(null); update.mutate(); }
  function submitPassword(e: FormEvent) { e.preventDefault(); setSaved(null); if (!mismatch) changePassword.mutate(); }

  return (
    <>
      <PageHeader title="Profile" subtitle={<>{p.email} · {p.roleName} · member since {fmtDateTime(p.createdAt)}{p.lastLogin && <> · last sign-in {fmtDateTime(p.lastLogin)}</>}</>} />
      {saved && <div className="mb-5"><Banner kind="success">{saved}</Banner></div>}

      <div className="grid gap-5 lg:grid-cols-2">
        <form onSubmit={submitProfile} className="card space-y-4 p-5">
          <h2 className="flex items-center gap-2 font-semibold"><UserRound className="h-5 w-5 text-brand-600" /> Your details</h2>
          {update.error && <Banner>{update.error.message}</Banner>}
          <Field label="Full name"><input className="input" required maxLength={100} value={form.fullName} onChange={(e) => setForm({ ...form, fullName: e.target.value })} /></Field>
          <Field label="Email" hint="The email address is your sign-in name and cannot be changed here."><input className="input" value={p.email} disabled /></Field>
          <Field label="Phone (optional)"><input className="input" value={form.phone} onChange={(e) => setForm({ ...form, phone: e.target.value })} placeholder="+90 5xx xxx xx xx" /></Field>
          <label className="flex items-start gap-2 text-sm">
            <input type="checkbox" className="mt-0.5 accent-brand-600" checked={form.emailNotifications} onChange={(e) => setForm({ ...form, emailNotifications: e.target.checked })} />
            <span>Email me when an alert is raised<span className="block text-xs text-slate-400">Goal warnings, unusual days and unknown loads</span></span>
          </label>
          <div className="flex justify-end"><button className="btn-primary" disabled={update.isPending}>{update.isPending && <Spinner className="h-4 w-4 text-white" />} Save</button></div>
        </form>

        <div className="space-y-5">
          <form onSubmit={submitPassword} className="card space-y-4 p-5">
            <h2 className="flex items-center gap-2 font-semibold"><KeyRound className="h-5 w-5 text-brand-600" /> Change password</h2>
            {changePassword.error && <Banner>{changePassword.error.message}</Banner>}
            <Field label="Current password"><input className="input" type="password" required autoComplete="current-password" value={pw.current} onChange={(e) => setPw({ ...pw, current: e.target.value })} /></Field>
            <div className="grid gap-4 sm:grid-cols-2">
              <Field label="New password" hint="At least 8 characters, with a letter and a digit"><input className="input" type="password" required minLength={8} autoComplete="new-password" value={pw.next} onChange={(e) => setPw({ ...pw, next: e.target.value })} /></Field>
              <Field label="Repeat" error={mismatch ? "The passwords do not match." : undefined}><input className="input" type="password" required autoComplete="new-password" value={pw.repeat} onChange={(e) => setPw({ ...pw, repeat: e.target.value })} /></Field>
            </div>
            <div className="flex justify-end"><button className="btn-primary" disabled={changePassword.isPending || mismatch}>{changePassword.isPending && <Spinner className="h-4 w-4 text-white" />} Change password</button></div>
          </form>

          {p.houses.length > 0 && (
            <div className="card p-5">
              <h2 className="mb-3 flex items-center gap-2 font-semibold"><Home className="h-5 w-5 text-brand-600" /> Your houses</h2>
              <ul className="divide-y divide-slate-100">
                {p.houses.map((h) => (
                  <li key={h.houseId} className="flex items-center justify-between py-2.5 text-sm">
                    <span>{h.houseName} <span className="text-slate-400">· {h.city}</span></span>
                    <Link to="/dashboard" className="text-brand-700 hover:underline" onClick={() => select(h.houseId)}>Open dashboard</Link>
                  </li>
                ))}
              </ul>
            </div>
          )}
        </div>
      </div>
    </>
  );
}
