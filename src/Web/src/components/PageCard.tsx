import { Card, Group, Text } from "@mantine/core";
import React from "react";

export default function PageCard({
  title,
  right,
  children,
}: {
  title: string;
  right?: React.ReactNode;
  children: React.ReactNode;
}) {
  return (
    <Card withBorder radius="lg" p="md">
      <Group justify="space-between" mb="sm">
        <Text fw={700}>{title}</Text>
        {right}
      </Group>
      {children}
    </Card>
  );
}
