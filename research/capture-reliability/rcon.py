"""Loopback research control; password is read from an ignored private file."""
import pathlib
import socket
import struct
import sys


def command(secret_file, text, port=27145):
    with socket.create_connection(('127.0.0.1', port), timeout=3) as connection:
        connection.settimeout(3)

        def send(identity, kind, value):
            data = struct.pack('<ii', identity, kind) + value.encode() + b'\0\0'
            connection.sendall(struct.pack('<i', len(data)) + data)

        def exact(count):
            data = b''
            while len(data) < count:
                part = connection.recv(count - len(data))
                if not part:
                    raise EOFError('RCON closed')
                data += part
            return data

        def receive():
            length = struct.unpack('<i', exact(4))[0]
            if not 10 <= length <= 1024 * 1024:
                raise ValueError('Invalid RCON frame')
            packet = exact(length)
            return (*struct.unpack('<ii', packet[:8]), packet[8:-2].decode(errors='replace'))

        send(1, 3, pathlib.Path(secret_file).read_text().strip())
        while True:
            identity, kind, value = receive()
            if identity == -1:
                raise PermissionError('RCON authentication rejected')
            if identity == 1 and kind == 2:
                break
        send(2, 2, text)
        send(99, 2, 'echo CR_RESPONSE_END')
        output = []
        while True:
            identity, _, value = receive()
            if identity == 99:
                break
            if identity == 2:
                output.append(value)
        return ''.join(output)


if __name__ == '__main__':
    print(command(sys.argv[1], sys.argv[2]))
