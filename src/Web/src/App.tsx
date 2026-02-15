import { AppShell, Group, NavLink, Title } from "@mantine/core";
import { IconUsers, IconShoppingCart } from "@tabler/icons-react";
import { Link, Route, Routes, useLocation } from "react-router-dom";
import CustomersPage from "./pages/CustomersPage";
import OrdersPage from "./pages/OrdersPage";
import OrderDetailsPage from "./pages/OrderDetailsPage";
import AuthPanel from "./components/AuthPanel";
import ErrorBoundary from "./components/ErrorBoundary";

export default function App() {
  const loc = useLocation();

  return (
    <AppShell
      padding="md"
      header={{ height: 60 }}
      navbar={{ width: 260, breakpoint: "sm" }}
    >
      <AppShell.Header>
        <Group h="100%" px="md" justify="space-between">
          <Title order={3}>OrderMgmt</Title>
          <AuthPanel />
        </Group>
      </AppShell.Header>

      <AppShell.Navbar p="md">
        <NavLink
          component={Link}
          to="/customers"
          label="Customers"
          leftSection={<IconUsers size={18} />}
          active={loc.pathname.startsWith("/customers") || loc.pathname === "/"}
        />
        <NavLink
          component={Link}
          to="/orders"
          label="Orders"
          leftSection={<IconShoppingCart size={18} />}
          active={loc.pathname.startsWith("/orders")}
        />
      </AppShell.Navbar>

      <AppShell.Main>
        <ErrorBoundary>
        <Routes>
          <Route path="/" element={<CustomersPage />} />
          <Route path="/customers" element={<CustomersPage />} />
          <Route path="/orders" element={<OrdersPage />} />
          <Route path="/orders/:id" element={<OrderDetailsPage />} />
        </Routes>
        </ErrorBoundary>
      </AppShell.Main>      
    </AppShell>
  );
}
