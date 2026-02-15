import { useEffect, useMemo, useState } from "react";
import {
  Button,
  Group,
  Loader,
  Pagination,
  Table,
  Text,
  TextInput,
  Grid,
  Notification,
} from "@mantine/core";
import { IconSearch, IconCheck, IconX } from "@tabler/icons-react";
import PageCard from "../components/PageCard";
import { api, type Customer } from "../api";

export default function CustomersPage() {
  const [items, setItems] = useState<Customer[]>([]);
  const [search, setSearch] = useState("");
  const [page, setPage] = useState(1);
  const pageSize = 20;
  const [total, setTotal] = useState(0);

  const [name, setName] = useState("");
  const [email, setEmail] = useState("");
  const [countryCode, setCountryCode] = useState("ZA");

  const [err, setErr] = useState<string | null>(null);
  const [ok, setOk] = useState<string | null>(null);
  const [busyList, setBusyList] = useState(false);
  const [busyCreate, setBusyCreate] = useState(false);

  const totalPages = useMemo(() => Math.max(1, Math.ceil(total / pageSize)), [total]);

  async function load(p = page) {
    setBusyList(true);
    setErr(null);
    try {
      const { data } = await api.customers.list({ search: search || undefined, page: p, pageSize });
      setItems(data.items);
      setTotal(data.totalCount);
    } catch (e: any) {
      setErr(e.message ?? "Failed to load customers");
    } finally {
      setBusyList(false);
    }
  }

  useEffect(() => {
    load(1);
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  useEffect(() => {
    load(page);
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [page]);

  async function onSearch() {
    setPage(1);
    await load(1);
  }

  async function onCreate() {
    setBusyCreate(true);
    setErr(null);
    setOk(null);
    try {
      await api.customers.create({ name, email, countryCode });
      setOk("Customer created");
      setName("");
      setEmail("");
      setCountryCode("ZA");
      setPage(1);
      await load(1);
    } catch (e: any) {
      setErr(e.message ?? "Failed to create customer");
    } finally {
      setBusyCreate(false);
    }
  }

  const rows = items.map((c) => (
    <Table.Tr key={c.id}>
      <Table.Td>
        <Text fw={600}>{c.name}</Text>
        <Text size="xs" c="dimmed">
          {c.id}
        </Text>
      </Table.Td>
      <Table.Td>{c.email}</Table.Td>
      <Table.Td>{c.countryCode}</Table.Td>
      <Table.Td>{new Date(c.createdAtUtc).toLocaleString()}</Table.Td>
    </Table.Tr>
  ));

  return (
    <Grid>
      <Grid.Col span={{ base: 12, md: 5 }}>
        <PageCard title="Create customer">
          <Grid>
            <Grid.Col span={12}>
              <TextInput label="Name" value={name} onChange={(e) => setName(e.currentTarget.value)} />
            </Grid.Col>
            <Grid.Col span={12}>
              <TextInput label="Email" value={email} onChange={(e) => setEmail(e.currentTarget.value)} />
            </Grid.Col>
            <Grid.Col span={12}>
              <TextInput
                label="Country code"
                description="SADC country code (e.g. ZA)"
                value={countryCode}
                onChange={(e) => setCountryCode(e.currentTarget.value.toUpperCase())}
              />
            </Grid.Col>

            <Grid.Col span={12}>
              <Button fullWidth loading={busyCreate} onClick={onCreate}>
                Create
              </Button>
            </Grid.Col>
          </Grid>

          {err && (
            <Notification mt="md" color="red" icon={<IconX size={16} />} onClose={() => setErr(null)}>
              {err}
            </Notification>
          )}
          {ok && (
            <Notification mt="md" color="teal" icon={<IconCheck size={16} />} onClose={() => setOk(null)}>
              {ok}
            </Notification>
          )}
        </PageCard>
      </Grid.Col>

      <Grid.Col span={{ base: 12, md: 7 }}>
        <PageCard
          title="Customers"
          right={
            <Group gap="xs">
              <TextInput
                placeholder="Search name or email"
                value={search}
                onChange={(e) => setSearch(e.currentTarget.value)}
                leftSection={<IconSearch size={16} />}
              />
              <Button variant="light" onClick={onSearch}>
                Search
              </Button>
            </Group>
          }
        >
          {busyList ? (
            <Group justify="center" py="xl">
              <Loader />
            </Group>
          ) : (
            <Table striped highlightOnHover withTableBorder withColumnBorders>
              <Table.Thead>
                <Table.Tr>
                  <Table.Th>Name</Table.Th>
                  <Table.Th>Email</Table.Th>
                  <Table.Th>Country</Table.Th>
                  <Table.Th>Created</Table.Th>
                </Table.Tr>
              </Table.Thead>
              <Table.Tbody>
                {rows.length ? (
                  rows
                ) : (
                  <Table.Tr>
                    <Table.Td colSpan={4}>
                      <Text c="dimmed">No customers found.</Text>
                    </Table.Td>
                  </Table.Tr>
                )}
              </Table.Tbody>
            </Table>
          )}

          <Group justify="space-between" mt="md">
            <Text size="sm" c="dimmed">
              Total: {total}
            </Text>
            <Pagination value={page} onChange={setPage} total={totalPages} />
          </Group>
        </PageCard>
      </Grid.Col>
    </Grid>
  );
}
