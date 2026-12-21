import socket
import threading

HOST = "127.0.0.1"
PORT = 38282


def receive_messages(connection):
    try:
        with connection.makefile(
            "r", encoding="utf-8-sig"
        ) as reader:

            for line in reader:
                message = line.strip()

                if message.startswith("CHECK"):
                    print(f"\n[LOCATION] {message[6:]}")

                elif message.startswith("SCORE"):
                    print(f"\n[SCORE] {message[6:]}")

                elif message.startswith("SUCCESS"):
                    print(f"\n[ITEM RECEIVED] {message[8:]}")

                elif message.startswith("ERROR"):
                    print(f"\n[ERROR] {message[6:]}")

                else:
                    print(f"\n[SERVER] {message}")

    except OSError as error:
        print(f"\nConnection error: {error}")

    finally:
        print("\nDisconnected from Mini Motorways.")


def main():
    print("================================")
    print("Mini Motorways AP Test Client")
    print("Version 0.0.7")
    print("================================")

    try:
        connection = socket.create_connection(
            (HOST, PORT),
            timeout=5
        )

        connection.settimeout(None)

    except OSError as error:
        print(f"Could not connect: {error}")
        print("Make sure Mini Motorways is running.")
        return

    print("Connected successfully!\n")

    receiver = threading.Thread(
        target=receive_messages,
        args=(connection,),
        daemon=True
    )

    receiver.start()

    print("Available commands:")
    print("  PING")
    print("  STATUS")
    print("  ITEM Concrete 10")
    print("  ITEM Motorway 1")
    print("  ITEM Bridge 1")
    print("  ITEM Roundabout 1")
    print("  ITEM TrafficLight 2")
    print("  ITEM Tunnel 1")
    print("  EXIT")

    try:
        while True:
            command = input("\n> ").strip()

            if command.upper() == "EXIT":
                break

            if not command:
                continue

            message = (command.strip() + "\n").encode("ascii")

            print(f"[DEBUG] Sending: {message!r}", flush=True)

            connection.sendall(message)

            print("[DEBUG] Command sent!", flush=True)

    except (KeyboardInterrupt, EOFError):
        pass

    except OSError as error:
        print(f"Connection error: {error}")

    finally:
        try:
            connection.shutdown(socket.SHUT_RDWR)
        except OSError:
            pass

        connection.close()


if __name__ == "__main__":
    main()