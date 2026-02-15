import React from "react";
import { Alert } from "@mantine/core";

export default class ErrorBoundary extends React.Component<
  { children: React.ReactNode },
  { error?: Error }
> {
  state = { error: undefined as Error | undefined };

  static getDerivedStateFromError(error: Error) {
    return { error };
  }

  render() {
    if (this.state.error) {
      return (
        <Alert color="red" title="UI crashed">
          {this.state.error.message}
        </Alert>
      );
    }
    return this.props.children;
  }
}
