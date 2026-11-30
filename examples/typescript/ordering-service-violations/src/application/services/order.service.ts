// expect: ddd/service-implements-port
// A service must implement a port from an interfaces/ folder.
export class OrderService {
  async place(): Promise<void> {}
}
