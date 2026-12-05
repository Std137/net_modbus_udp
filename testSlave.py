import socket

# --- Построение кадра: addr=0x10, func=0x02, reg=0x00FF, CRC-16/Modbus ---
def crc16_modbus(data: bytes) -> int:
    crc = 0xFFFF
    for b in data:
        crc ^= b
        for _ in range(8):
            if crc & 1:
                crc = (crc >> 1) ^ 0xA001
            else:
                crc >>= 1
    return crc

payload = bytes([0x10, 0x02, 0x00, 0xFF])
crc = crc16_modbus(payload)
frame = payload + bytes([crc & 0xFF, (crc >> 8) & 0xFF])   # 10 02 00 FF E5 64

print(f"Отправляю: {frame.hex(' ')}")

# --- Сокет с broadcast и таймаутом ---
sock = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)
sock.setsockopt(socket.SOL_SOCKET, socket.SO_BROADCAST, 1)
sock.settimeout(3.0)

# --- Широковещательная отправка ---
sock.sendto(frame, ('255.255.255.255', 11000))

# --- Приём ответа (без проверок) ---
try:
    while True:
        data, addr = sock.recvfrom(1024)
        print(f"Ответ от {addr}: {data.hex(' ')}")
        text = data[3:-2].decode('utf-8', errors='replace')
        print(f"Текст: {text}")
except socket.timeout:
    print("Больше нет ответов")
sock.close()