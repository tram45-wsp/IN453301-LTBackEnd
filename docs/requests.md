# Lệnh kiểm thử API (curl)

Đảm bảo PostgreSQL đã nạp `sql/01-schema.sql`, `sql/02-seed.sql` và API đang chạy tại `http://localhost:5000`.

```bash
# 1. Xem danh sách đăng ký của khoá học 2 -> 200 OK
curl -i http://localhost:5000/api/v1/courses/2/registrations

# 2. Tạo đăng ký mới (học viên 5 vào khoá 2) -> 201 Created (+ header Location)
curl -i -X POST http://localhost:5000/api/v1/courses/2/registrations \
  -H "Content-Type: application/json" \
  -d '{"memberId": 5}'

# 3. Tạo đăng ký trùng (học viên 5 vào khoá 2 lần nữa) -> 409 Conflict (Problem Details)
curl -i -X POST http://localhost:5000/api/v1/courses/2/registrations \
  -H "Content-Type: application/json" \
  -d '{"memberId": 5}'

# 4. Xác nhận đăng ký vừa tạo (thay 8 bằng id trả về ở bước 2) -> 200 OK
curl -i -X PATCH http://localhost:5000/api/v1/registrations/8 \
  -H "Content-Type: application/json" \
  -d '{"status": "confirmed"}'

# 5. Huỷ đăng ký vừa tạo -> 204 No Content
curl -i -X DELETE http://localhost:5000/api/v1/registrations/8
```
