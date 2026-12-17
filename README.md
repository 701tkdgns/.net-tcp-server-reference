# .NET TCP Server Reference

A reference implementation of a TCP server built with C# and .NET.

This project shows how to design and implement a reusable
TCP server architecture using `SocketAsyncEventArgs` (SAEA),
asynchronous I/O, custom packet framing, and session management.

## Features

### Networking

- TCP socket communication
- `SocketAsyncEventArgs` (SAEA) based asynchronous I/O
- Reusable socket event arguments
- Asynchronous send and receive loops
- Bounded outbound message queues
- Connection lifecycle management

### Protocol

- Custom binary packet headers
- Length-based packet framing
- Big-endian byte ordering
- JSON payload serialization
- Packet size validation
- Partial packet handling

### Chat Application

- Channel and room management
- Room-based message broadcasting
- Client connection and disconnection handling
- HTTP health check endpoint
- Room statistics API