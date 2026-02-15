import { Button, Group, Select, TextInput } from "@mantine/core";
import { useState } from "react";

async function getDevToken(role: string) {
  const res = await fetch(`/api/dev/auth/token?role=${encodeURIComponent(role)}`, { method: "POST" });
  if (!res.ok) throw new Error(`${res.status} ${res.statusText}`);
  return (await res.json()) as { access_token: string };
}

export default function AuthPanel() {
  const [role, setRole] = useState<string>("Admin");
  const [token, setToken] = useState<string>(localStorage.getItem("token") ?? "");
  const [busy, setBusy] = useState(false);

  async function fetchToken() {
    setBusy(true);
    try {
      const t = await getDevToken(role);
      localStorage.setItem("token", t.access_token);
      setToken(t.access_token);
    } finally {
      setBusy(false);
    }
  }

  function saveToken() {
    localStorage.setItem("token", token);
  }

  function clear() {
    localStorage.removeItem("token");
    setToken("");
  }

  return (
    <Group gap="xs">
      <Select
        data={["Admin", "User"]}
        value={role}
        onChange={(v) => setRole(v ?? "Admin")}
        w={110}
      />
      <Button size="xs" loading={busy} onClick={fetchToken} variant="light">
        Get Dev Token
      </Button>

      <TextInput
        size="xs"
        placeholder="Paste token..."
        value={token}
        onChange={(e) => setToken(e.currentTarget.value)}
        w={260}
      />
      <Button size="xs" onClick={saveToken} variant="light">
        Save
      </Button>
      <Button size="xs" onClick={clear} color="red" variant="subtle">
        Clear
      </Button>
    </Group>
  );
}
