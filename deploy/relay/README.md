# Релей к Telegram Bot API

`api.telegram.org` недоступен из российских дата-центров, а приложение с данными гостей должно работать в РФ (ADR-016). Поэтому запросы бота идут через Caddy на небольшом VPS за рубежом:

```
приложение (VPS в РФ) ──HTTPS──▶ Caddy (VPS за рубежом) ──HTTPS──▶ api.telegram.org
```

Конфигурация — [Caddyfile](Caddyfile). Что делает релей:

- **пускает только наш сервер** (`remote_ip`) и только методы Bot API (`/bot<токен>/<метод>`). На всё остальное соединение закрывается без ответа (`abort`), и снаружи не видно, что здесь прокси. **Без allowlist это открытый прокси**: им сможет пользоваться кто угодно со своим ботом;
- **ничего не логирует и не хранит**. Журнал доступа (access log) не включён, а журнал ошибок обработки исключён: в нём оказался бы URL запроса, а в URL лежит токен бота. В systemd-журнале остаются только запуск и выпуск сертификатов. Это важно и для трансграничной передачи ПДн (раздел 14.3 ARCHITECTURE);
- **подменяет `Host` на `api.telegram.org`** и не передаёт Telegram заголовки `X-Forwarded-*` с IP нашего сервера;
- **сам получает и продлевает сертификат** Let's Encrypt для поддомена релея. HTTPS обязателен: токен бота передаётся в URL каждого запроса.

Домен и разрешённые IP задаются переменными окружения на VPS и в git не попадают:

| Переменная | Пример | Что это |
|------------|--------|---------|
| `RELAY_DOMAIN` | `relay.example.ru` | Поддомен релея, A-запись указывает на зарубежный VPS |
| `RELAY_ALLOWED_IPS` | `203.0.113.10` | IP сервера в РФ (несколько адресов или подсетей CIDR — через пробел) |

Если не задан `RELAY_DOMAIN`, Caddy не запустится. Если не задан `RELAY_ALLOWED_IPS`, релей никого не пустит. Открытым он не окажется ни в каком случае.

## Настройка VPS

Нужно: VPS с Ubuntu 24.04 в стране из перечня РКН с адекватной защитой ПДн (уточнить с юристом, раздел 14.3), поддомен с A-записью на этот VPS и IP сервера в РФ. Команды выполняются на VPS.

1. **Firewall:** открыты только SSH, 80 (Let's Encrypt проверяет домен по HTTP) и 443.

   ```bash
   sudo ufw allow OpenSSH && sudo ufw allow 80/tcp && sudo ufw allow 443/tcp && sudo ufw enable
   ```

2. **Caddy из официального репозитория** (обновляется вместе с системой через `apt upgrade`):

   ```bash
   sudo apt install -y debian-keyring debian-archive-keyring apt-transport-https curl
   curl -1sLf 'https://dl.cloudsmith.io/public/caddy/stable/gpg.key' | sudo gpg --dearmor -o /usr/share/keyrings/caddy-stable-archive-keyring.gpg
   curl -1sLf 'https://dl.cloudsmith.io/public/caddy/stable/debian.deb.txt' | sudo tee /etc/apt/sources.list.d/caddy-stable.list
   sudo chmod o+r /usr/share/keyrings/caddy-stable-archive-keyring.gpg /etc/apt/sources.list.d/caddy-stable.list
   sudo apt update && sudo apt install -y caddy
   ```

3. **Конфигурация.** Скопируйте `Caddyfile` из репозитория (с локальной машины):

   ```powershell
   scp deploy/relay/Caddyfile <user>@<vps>:/tmp/Caddyfile
   ```

   и положите его на место (на VPS):

   ```bash
   sudo install -m 644 /tmp/Caddyfile /etc/caddy/Caddyfile
   ```

4. **Переменные окружения** — в override systemd-службы. Команда откроет редактор:

   ```bash
   sudo systemctl edit caddy
   ```

   ```ini
   [Service]
   Environment="RELAY_DOMAIN=relay.example.ru"
   Environment="RELAY_ALLOWED_IPS=203.0.113.10"
   ```

   Если сервер в РФ выходит в интернет и по IPv6, добавьте его IPv6-адрес в `RELAY_ALLOWED_IPS`: иначе часть запросов придёт с адреса, которого нет в списке.

5. **Запуск** и проверка, что сертификат получен:

   ```bash
   sudo systemctl restart caddy && sudo journalctl -u caddy -n 30 --no-pager
   ```

   В журнале должна быть строка `certificate obtained successfully` для вашего домена.

## Проверка

С сервера в РФ должен прийти ответ `"ok":true`. Токен вводится через `read -s`, чтобы не остался в истории команд:

```bash
read -rs TOKEN && curl -s "https://relay.example.ru/bot$TOKEN/getMe"; unset TOKEN
```

С любого другого адреса ответа быть не должно: `curl: (52) Empty reply from server`. Если такой же ответ приходит и с сервера в РФ, его адреса нет в `RELAY_ALLOWED_IPS`; узнать адрес можно командой `curl -s https://ifconfig.me`.

## Подключение приложения

На сервере в РФ задайте переменную окружения (в Dokploy, шаг 5.4):

```
Telegram__ApiBaseUrl=https://relay.example.ru
```

Без неё приложение ходит напрямую на `api.telegram.org`. Так удобно локально, если Telegram доступен.

## Обслуживание

- **Сменился IP сервера в РФ:** поправьте `RELAY_ALLOWED_IPS` (`sudo systemctl edit caddy`) и выполните `sudo systemctl restart caddy`.
- **Изменился Caddyfile в репозитории:** повторите шаг 3 и `sudo systemctl reload caddy` (без разрыва текущих соединений).
- **Обновления:** `sudo apt update && sudo apt upgrade`. Caddy обновляется вместе с системой.

## Локальная проверка конфигурации

Конфиг можно проверить на своей машине в Docker, без домена и сертификата: релей слушает HTTP на порту 8090 и пускает всех. Это только для проверки, на сервере так делать нельзя.

```powershell
docker run --rm -p 127.0.0.1:8090:8080 -v "${PWD}/deploy/relay/Caddyfile:/etc/caddy/Caddyfile:ro" -e RELAY_DOMAIN=http://:8080 -e RELAY_ALLOWED_IPS=0.0.0.0/0 caddy:2
```

В другом окне: `curl.exe http://127.0.0.1:8090/bot<токен>/getMe` должен вернуть `"ok":true`, а `curl.exe http://127.0.0.1:8090/` — пустой ответ.
