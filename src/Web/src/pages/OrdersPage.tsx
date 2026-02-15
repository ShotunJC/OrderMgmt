import { useEffect, useMemo, useState } from "react";
import {
  ActionIcon,
  Button,
  Group,
  Loader,
  NumberInput,
  Pagination,
  Select,
  Table,
  Text,
  TextInput,
  Grid,
  Notification,
  Badge,
} from "@mantine/core";
import { IconPlus, IconTrash, IconCheck, IconX } from "@tabler/icons-react";
import { Link } from "react-router-dom";
import PageCard from "../components/PageCard";
import { api, statusFromInt, type Customer, type Order, type OrderStatus } from "../api";

const STATUSES: OrderStatus[] = ["Pending", "Paid", "Fulfilled", "Cancelled"];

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

export default function OrdersPage() {
  const [customers, setCustomers] = useState<Customer[]>([]);

  // create order
  const [customerId, setCustomerId] = useState<string>("");
  const [currencyCode, setCurrencyCode] = useState("ZAR");
  const [lineItems, setLineItems] = useState([{ productSku: "SKU-1", quantity: 1, unitPrice: 10 }]);

  // list
  const [orders, setOrders] = useState<Order[]>([]);
  const [filterCustomerId, setFilterCustomerId] = useState<string>("");
  const [filterStatus, setFilterStatus] = useState<OrderStatus | "">("");
  const [page, setPage] = useState(1);
  const pageSize = 20;
  const [total, setTotal] = useState(0);

  const [busyCreate, setBusyCreate] = useState(false);
  const [busyList, setBusyList] = useState(false);
  const [err, setErr] = useState<string | null>(null);
  const [ok, setOk] = useState<string | null>(null);

  const totalPages = useMemo(() => Math.max(1, Math.ceil(total / pageSize)), [total]);
  const computedTotal = useMemo(
    () => lineItems.reduce((sum, li) => sum + (li.quantity || 0) * (li.unitPrice || 0), 0),
    [lineItems]
  );

  async function loadCustomers() {
    const { data } = await api.customers.list({ page: 1, pageSize: 200 });
    setCustomers(data.items);
    if (!customerId && data.items.length) setCustomerId(data.items[0].id);
  }

  async function loadOrders(p = page) {
    setBusyList(true);
    setErr(null);
    try {
      const { data } = await api.orders.list({
        customerId: filterCustomerId || undefined,
        status: (filterStatus || undefined) as any,
        page: p,
        pageSize,
      });

      setOrders(data.items);
      setTotal(data.totalCount);
    } catch (e: any) {
      setErr(e.message ?? "Failed to load orders");
    } finally {
      setBusyList(false);
    }
  }

  useEffect(() => {
    loadCustomers();
    loadOrders(1);
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  useEffect(() => {
    loadOrders(page);
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [page]);

  function setLineItem(i: number, patch: Partial<(typeof lineItems)[number]>) {
    setLineItems((prev) => prev.map((x, idx) => (idx === i ? { ...x, ...patch } : x)));
  }

  async function createOrder() {
    setBusyCreate(true);
    setErr(null);
    setOk(null);

    try {
      await api.orders.create({
        customerId,
        currencyCode,
        lineItems: lineItems.map((x) => ({
          productSku: x.productSku,
          quantity: Number(x.quantity),
          unitPrice: Number(x.unitPrice),
        })),
      });

      setOk("Order created");
      setPage(1);
      await loadOrders(1);
    } catch (e: any) {
      setErr(e.message ?? "Failed to create order");
    } finally {
      setBusyCreate(false);
    }
  }

  async function applyFilters() {
    setPage(1);
    await loadOrders(1);
  }

  const customerOptions = customers.map((c) => ({ value: c.id, label: `${c.name} (${c.countryCode})` }));
  const statusOptions = STATUSES.map((s) => ({ value: s, label: s }));

  return (
    <Grid>
      <Grid.Col span={{ base: 12, md: 5 }}>
        <PageCard title="Create order">
          <Grid>
            <Grid.Col span={12}>
              <Select
                label="Customer"
                data={customerOptions}
                value={customerId}
                onChange={(v) => setCustomerId(v ?? "")}
                searchable
              />
            </Grid.Col>

            <Grid.Col span={12}>
              <TextInput
                label="Currency"
                value={currencyCode}
                onChange={(e) => setCurrencyCode(e.currentTarget.value.toUpperCase())}
              />
            </Grid.Col>

            <Grid.Col span={12}>
              <Text fw={700} mb={6}>
                Line items
              </Text>

              <Grid>
                {lineItems.map((li, i) => (
                  <Grid.Col key={i} span={12}>
                    <Group align="end" gap="xs">
                      <TextInput
                        label="SKU"
                        value={li.productSku}
                        onChange={(e) => setLineItem(i, { productSku: e.currentTarget.value })}
                        style={{ flex: 2 }}
                      />
                      <NumberInput
                        label="Qty"
                        value={li.quantity}
                        onChange={(v) => setLineItem(i, { quantity: Number(v || 0) })}
                        min={1}
                        style={{ width: 110 }}
                      />
                      <NumberInput
                        label="Unit"
                        value={li.unitPrice}
                        onChange={(v) => setLineItem(i, { unitPrice: Number(v || 0) })}
                        min={0}
                        decimalScale={2}
                        style={{ width: 140 }}
                      />
                      <ActionIcon
                        color="red"
                        variant="light"
                        onClick={() => setLineItems((prev) => prev.filter((_, idx) => idx !== i))}
                        disabled={lineItems.length <= 1}
                        aria-label="Remove"
                      >
                        <IconTrash size={16} />
                      </ActionIcon>
                    </Group>
                  </Grid.Col>
                ))}

                <Grid.Col span={12}>
                  <Button
                    leftSection={<IconPlus size={16} />}
                    variant="light"
                    onClick={() => setLineItems((p) => [...p, { productSku: "", quantity: 1, unitPrice: 0 }])}
                  >
                    Add line item
                  </Button>
                </Grid.Col>

                <Grid.Col span={12}>
                  <Group justify="space-between">
                    <Text c="dimmed">Total:</Text>
                    <Text fw={800}>{computedTotal.toFixed(2)}</Text>
                  </Group>
                </Grid.Col>
              </Grid>
            </Grid.Col>

            <Grid.Col span={12}>
              <Button fullWidth loading={busyCreate} onClick={createOrder}>
                Create order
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
          title="Orders"
          right={
            <Group gap="xs" wrap="wrap">
              <Select
                placeholder="All customers"
                data={[{ value: "", label: "All customers" }, ...customerOptions]}
                value={filterCustomerId}
                onChange={(v) => setFilterCustomerId(v ?? "")}
                searchable
                w={220}
              />
              <Select
                placeholder="All statuses"
                data={[{ value: "", label: "All statuses" }, ...statusOptions]}
                value={filterStatus}
                onChange={(v) => setFilterStatus((v ?? "") as any)}
                w={170}
              />
              <Button variant="light" onClick={applyFilters}>
                Apply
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
                  <Table.Th>Order</Table.Th>
                  <Table.Th>Status</Table.Th>
                  <Table.Th>Currency</Table.Th>
                  <Table.Th>Total</Table.Th>
                  <Table.Th>Created</Table.Th>
                </Table.Tr>
              </Table.Thead>
              <Table.Tbody>
                {orders.length ? (
                  orders.map((o) => (
                    <Table.Tr key={o.id}>
                      <Table.Td>
                        <Text fw={700}>
                          <Link to={`/orders/${o.id}`} style={{ color: "inherit", textDecoration: "none" }}>
                            {o.id.slice(0, 8)}…
                          </Link>
                        </Text>
                        <Text size="xs" c="dimmed">
                          Customer: {o.customerId.slice(0, 8)}…
                        </Text>
                      </Table.Td>
                      <Table.Td>
                        <Badge color={statusColor(statusFromInt(o.status))} variant="light">
                          {statusFromInt(o.status)}
                        </Badge>
                      </Table.Td>
                      <Table.Td>{o.currencyCode}</Table.Td>
                      <Table.Td>{Number(o.totalAmount).toFixed(2)}</Table.Td>
                      <Table.Td>{new Date(o.createdAtUtc).toLocaleString()}</Table.Td>
                    </Table.Tr>
                  ))
                ) : (
                  <Table.Tr>
                    <Table.Td colSpan={5}>
                      <Text c="dimmed">No orders found.</Text>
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
