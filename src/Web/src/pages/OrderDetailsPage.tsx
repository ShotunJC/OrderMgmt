import { useEffect, useMemo, useState } from "react";
import { Link, useParams } from "react-router-dom";
import {
  Badge,
  Button,
  Card,
  Code,
  Group,
  Loader,
  Notification,
  SimpleGrid,
  Table,
  Text,
  TextInput,
  Title,
} from "@mantine/core";
import { IconRefresh, IconX } from "@tabler/icons-react";
import { api, type Order, type OrderStatus } from "../api";
import { statusFromInt } from "../api"

const nextStatuses: Record<OrderStatus, OrderStatus[]> = {
  Pending: ["Paid", "Cancelled"],
  Paid: ["Fulfilled", "Cancelled"],
  Fulfilled: [],
  Cancelled: [],
};

function statusColor(s: OrderStatus) {
  switch (s) {
    case "Pending":
      return "yellow";
    case "Paid":
      return "blue";
    case "Fulfilled":
      return "green";
    case "Cancelled":
      return "red";
  }
}

function newIdempotencyKey() {
  // fallback for environments without crypto.randomUUID
  return (globalThis.crypto?.randomUUID?.() ??
    `idem_${Date.now()}_${Math.random().toString(16).slice(2)}`);
}
export default function OrderDetailsPage() {
  const { id } = useParams<{ id: string }>();

  const [order, setOrder] = useState<Order | null>(null);
  const [etag, setEtag] = useState<string>(""); // quoted ETag header
  const [idemKey, setIdemKey] = useState<string>(newIdempotencyKey());
  const [busy, setBusy] = useState(false);
  const [loading, setLoading] = useState(true);
  const [err, setErr] = useState<string | null>(null);

    const allowed = useMemo(() => {
      if (!order) return [];
      return nextStatuses[statusFromInt(order.status)] ?? [];
    }, [order]);

  async function load() {
    if (!id) return;
    setErr(null);
    setLoading(true);
    try {
      const { order, etagHeader } = await api.orders.get(id);
      setOrder(order);
      setEtag(etagHeader ?? "");
    } catch (e: any) {
      setErr(e.message ?? "Failed to load order");
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => {
    load();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [id]);

  async function updateStatus(newStatus: OrderStatus) {
    if (!id || !order) return;

    setBusy(true);
    setErr(null);

    try {
      if (!etag) throw new Error("Missing ETag. Refresh the page.");

      const { data, headers } = await api.orders.updateStatus(id, newStatus , idemKey, etag);
      setOrder(data);

      const newEtag = headers.get("etag");
      if (newEtag) setEtag(newEtag);

      setIdemKey(newIdempotencyKey());
    } catch (e: any) {
      setErr(e.message ?? "Failed to update status");
    } finally {
      setBusy(false);
    }
  }

  if (!id) return <Text>Missing id</Text>;

  return (
    <div>
      <Group justify="space-between" mb="md">
        <Group gap="xs">
          <Link to="/orders" style={{ textDecoration: "none" }}>
            ← Back
          </Link>
          <Title order={3}>Order</Title>
        </Group>

        <Button leftSection={<IconRefresh size={16} />} variant="light" onClick={load}>
          Refresh
        </Button>
      </Group>

      {err && (
        <Notification color="red" icon={<IconX size={16} />} mb="md" onClose={() => setErr(null)}>
          {err}
        </Notification>
      )}

      {loading ? (
        <Group justify="center" py="xl">
          <Loader />
        </Group>
      ) : !order ? (
        <Text c="dimmed">Not found</Text>
      ) : (
        <SimpleGrid cols={{ base: 1, md: 2 }} spacing="md">
          <Card withBorder radius="lg" p="md">
            <Group justify="space-between" mb="sm">
              <Text fw={700}>Summary</Text>
              <Badge color={statusColor(statusFromInt(order.status))} variant="light">
                {statusFromInt(order.status)}
              </Badge>
            </Group>

            <Text size="sm" c="dimmed">
              Order ID
            </Text>
            <Code block>{order.id}</Code>

            <Group justify="space-between" mt="md">
              <div>
                <Text size="sm" c="dimmed">
                  Currency
                </Text>
                <Text fw={700}>{order.currencyCode}</Text>
              </div>
              <div>
                <Text size="sm" c="dimmed">
                  Total
                </Text>
                <Text fw={800}>{Number(order.totalAmount).toFixed(2)}</Text>
              </div>
            </Group>

            <Text size="sm" c="dimmed" mt="md">
              Created
            </Text>
            <Text>{new Date(order.createdAtUtc).toLocaleString()}</Text>

            <Text size="sm" c="dimmed" mt="md">
              Customer
            </Text>
            <Code block>{order.customerId}</Code>
          </Card>

          <Card withBorder radius="lg" p="md">
            <Text fw={700} mb="sm">
              Concurrency & Idempotency
            </Text>

            <Text size="sm" c="dimmed">
              ETag (If-Match)
            </Text>
            <Code block>{etag || "(none)"}</Code>

            <Text size="sm" c="dimmed" mt="md">
              Idempotency-Key
            </Text>
            <Group mt={6} gap="xs">
              <TextInput value={idemKey} onChange={(e) => setIdemKey(e.currentTarget.value)} style={{ flex: 1 }} />
              <Button variant="light" onClick={() => setIdemKey(newIdempotencyKey())}>
                New
              </Button>
            </Group>

            <Text fw={700} mt="md" mb={6}>
              Allowed transitions
            </Text>

            <Group gap="xs">
              {allowed.length === 0 ? (
                <Text c="dimmed">None</Text>
              ) : (
                allowed.map((s) => (
                  <Button key={s} disabled={busy} onClick={() => updateStatus(s)}>
                    Set {s}
                  </Button>
                ))
              )}
            </Group>
          </Card>

          <Card withBorder radius="lg" p="md" style={{ gridColumn: "1 / -1" }}>
            <Text fw={700} mb="sm">
              Line items
            </Text>

            <Table striped highlightOnHover withTableBorder withColumnBorders>
              <Table.Thead>
                <Table.Tr>
                  <Table.Th>SKU</Table.Th>
                  <Table.Th ta="right">Qty</Table.Th>
                  <Table.Th ta="right">Unit</Table.Th>
                  <Table.Th ta="right">Line Total</Table.Th>
                </Table.Tr>
              </Table.Thead>
              <Table.Tbody>
                {(order.lineItems ?? []).length ? (
                  (order.lineItems ?? []).map((li) => (
                    <Table.Tr key={li.id}>
                      <Table.Td>{li.productSku}</Table.Td>
                      <Table.Td ta="right">{li.quantity}</Table.Td>
                      <Table.Td ta="right">{Number(li.unitPrice).toFixed(2)}</Table.Td>
                      <Table.Td ta="right">{Number(li.lineTotal).toFixed(2)}</Table.Td>
                    </Table.Tr>
                  ))
                ) : (
                  <Table.Tr>
                    <Table.Td colSpan={4}>
                      <Text c="dimmed">No items</Text>
                    </Table.Td>
                  </Table.Tr>
                )}
              </Table.Tbody>
            </Table>
          </Card>
        </SimpleGrid>
      )}
    </div>
  );
}
