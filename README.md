# EduHub mini — Bài tập 02 (IN4533)

Bài làm hoàn chỉnh cho Bài tập 02, môn **IN4533 — Lập trình Back End** (MSSV: `0024418584`).

```text
sql/01-schema.sql   sql/02-seed.sql   sql/03-queries.sql   # Phần 1: Lược đồ, dữ liệu mẫu & truy vấn
docs/api.md         docs/requests.md                        # Phần 2 & 3.1: Đặc tả REST API & lệnh curl
src/                Minimal API (.NET 10 + Npgsql)          # Phần 3.2: API quản lý registrations
docker-compose.yml  PostgreSQL cho môi trường Docker
```

## Cách cài đặt PostgreSQL đã chọn

- **PostgreSQL cục bộ (PostgreSQL 15)** hoặc **Docker Compose (`docker-compose.yml`)**:
  - Docker: `docker compose up -d` (CSDL `eduhub_bt02`, user/password `postgres`, cổng `5432`).
  - Hoặc cài PostgreSQL trực tiếp rồi tạo CSDL `eduhub_bt02` và cấu hình connection string qua biến môi trường `ConnectionStrings__Default` (không đưa mật khẩu thật lên GitHub).

## Nạp CSDL và kiểm tra truy vấn SQL

Với Docker:

```bash
docker compose exec -T postgres psql -U postgres -d eduhub_bt02 < sql/01-schema.sql
docker compose exec -T postgres psql -U postgres -d eduhub_bt02 < sql/02-seed.sql
docker compose exec -T postgres psql -U postgres -d eduhub_bt02 < sql/03-queries.sql
```

Hoặc với `psql` cục bộ:

```bash
psql -h localhost -U postgres -d eduhub_bt02 -f sql/01-schema.sql
psql -h localhost -U postgres -d eduhub_bt02 -f sql/02-seed.sql
psql -h localhost -U postgres -d eduhub_bt02 -f sql/03-queries.sql
```

## Chạy API & kiểm thử

1. Cài .NET SDK 10+ và chạy API:

   ```bash
   cd src
   dotnet run
   ```

   API lắng nghe tại `http://localhost:5000`.

2. Các endpoint đã hoàn thiện (chi tiết tại [`docs/api.md`](docs/api.md) và [`docs/requests.md`](docs/requests.md)):
   - `GET /health` (`200 OK`)
   - `GET /api/v1/courses/{courseId}/registrations` (`200 OK`, `400`, `404`)
   - `GET /api/v1/registrations/{registrationId}` (`200 OK`, `400`, `404`)
   - `POST /api/v1/courses/{courseId}/registrations` (`201 Created` + header `Location`, `400`, `404`, `409 Conflict` Problem Details RFC 9457)
   - `PATCH /api/v1/registrations/{registrationId}` (`200 OK`, `400`, `404`, `409`)
   - `DELETE /api/v1/registrations/{registrationId}` (`204 No Content`, `400`, `404`, `409`)

## Nộp bài

- Nhánh nộp bài: `IN4533-BT02-0024418584-ToThiBichTram` (không đưa mật khẩu thật lên GitHub).
- Ảnh chụp màn hình kết quả chạy thực tế trong `docs/images/`:

### Kết nối PostgreSQL & tạo lược đồ
![Kết nối PostgreSQL và tạo bảng](docs/images/01-postgres-connect.png)

### Nạp dữ liệu mẫu & chạy truy vấn SQL
![Kết quả nạp dữ liệu và truy vấn SQL](docs/images/02-sql-queries.png)

### Kiểm thử Minimal API với curl
![Kết quả kiểm thử API](docs/images/03-api-test-results.png)
