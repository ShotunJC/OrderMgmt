export type OrderStatus = "Pending" | "Paid" | "Fulfilled" | "Cancelled";

export type PagedResponse<T> = {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
};

export function statusFromInt(v: number): OrderStatus {
  switch (v) {
    case 0: return "Pending";
    case 1: return "Paid";
    case 2: return "Fulfilled";
    case 3: return "Cancelled";
    default: return "Pending";
  }
}

export type Customer = {
  id: string;
  name: string;
  email: string;
  countryCode: string;
  createdAtUtc: string;
};

export type CreateCustomerRequest = {
  name: string;
  email: string;
  countryCode: string;
};

export type OrderLineItem = {
  id: string;
  productSku: string;
  quantity: number;
  unitPrice: number;
  lineTotal: number;
};

export type Order = {
  id: string;
  customerId: string;
  status: number;          
  createdAtUtc: string;
  currencyCode: string;
  totalAmount: number;
  lineItems: OrderLineItem[];
  eTag: string;            
};

export type CreateOrderRequest = {
  customerId: string;
  currencyCode: string;
  lineItems: { productSku: string; quantity: number; unitPrice: number }[];
};

export type UpdateOrderStatusRequest = {
  newStatus: OrderStatus;
};

function statusToInt(s: OrderStatus): number {
  switch (s) {
    case "Pending": return 0;
    case "Paid": return 1;
    case "Fulfilled": return 2;
    case "Cancelled": return 3;
  }
}
export const devAuth = {
  token: (role: string) =>
    request<{ access_token: string }>(`/dev/auth/token?role=${encodeURIComponent(role)}`, { method: "POST" }),
};

async function request<T>(path: string, init?: RequestInit): Promise<{ data: T; headers: Headers }> {
    const token = localStorage.getItem("token");
    const res = await fetch(path, {
      ...init,
      headers: {
      "Content-Type": "application/json",
      ...(token ? { Authorization: `Bearer ${token}` } : {}),
      ...(init?.headers ?? {}),
      },
    });

    
  const text = await res.text();
  const body = text ? JSON.parse(text) : null;

  if (!res.ok) {
    const msg = body?.error ?? `${res.status} ${res.statusText}`;
    throw new Error(msg);
  }

  return { data: body as T, headers: res.headers };
}

export const api = {
  customers: {
    list: (args: { search?: string; page?: number; pageSize?: number } = {}) => {
      const p = new URLSearchParams();
      if (args.search) p.set("search", args.search);
      if (args.page) p.set("page", String(args.page));
      if (args.pageSize) p.set("pageSize", String(args.pageSize));
      const qs = p.toString();
      return request<PagedResponse<Customer>>(`/api/customers${qs ? `?${qs}` : ""}`);
    },
    create: (req: CreateCustomerRequest) =>
      request<Customer>(`/api/customers`, { method: "POST", body: JSON.stringify(req) }),
  },

  orders: {
    list: (args: { customerId?: string; status?: OrderStatus; page?: number; pageSize?: number } = {}) => {
      const p = new URLSearchParams();
      if (args.customerId) p.set("customerId", args.customerId);
      if (args.status) p.set("status", args.status);
      if (args.page) p.set("page", String(args.page));
      if (args.pageSize) p.set("pageSize", String(args.pageSize));
      const qs = p.toString();
      return request<any>(`/api/orders${qs ? `?${qs}` : ""}`).then(({ data, headers }) => {
        return {
          data: {
            ...data,
            items: data.items,
          },
          headers,
        };
      });
    },

    get: async (orderId: string) => {
      const { data, headers } = await request<any>(`/api/orders/${orderId}`);
      //const normalized = normalizeOrder(data);
      const etagHeader = headers.get("etag"); 
      return { order: data, etagHeader };
    },

    create: (req: CreateOrderRequest) =>
      request<Order>(`/api/orders`, { method: "POST", body: JSON.stringify(req) }),

    updateStatus: async (orderId: string, newStatus: OrderStatus, idempotencyKey: string, ifMatch: string) => {
       const { data, headers } = await request<Order>(`/api/orders/${orderId}/status`, {
          method: "PUT",
          body: JSON.stringify({ newStatus: statusToInt(newStatus) }), 
          headers: {
            "Idempotency-Key": idempotencyKey,
            "If-Match": ifMatch,
        },
        
    });
    return { data: data, headers };
    }
  },
};
