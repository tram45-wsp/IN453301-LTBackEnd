# Thiết kế REST API — registrations

URI sử dụng danh từ số nhiều, không chứa động từ (`courses`, `registrations`).

| Chức năng | Method | URI | Mã thành công | Mã lỗi có thể gặp |
|---|---|---|---|---|
| Xem danh sách đăng ký của một khoá học | `GET` | `/api/v1/courses/{courseId}/registrations` | `200 OK` | `400 Bad Request`, `404 Not Found` |
| Tạo đăng ký | `POST` | `/api/v1/courses/{courseId}/registrations` | `201 Created` | `400 Bad Request`, `404 Not Found`, `409 Conflict` |
| Xác nhận đăng ký | `PATCH` | `/api/v1/registrations/{registrationId}` | `200 OK` | `400 Bad Request`, `404 Not Found`, `409 Conflict` |
| Huỷ đăng ký | `DELETE` | `/api/v1/registrations/{registrationId}` | `204 No Content` | `404 Not Found`, `409 Conflict` |

> Ghi chú: `GET /api/v1/registrations/{registrationId}` (`200 OK` / `404 Not Found`) cũng được cung cấp để header `Location` trả về từ `201 Created` trỏ tới tài nguyên hợp lệ.
> Ngoài `DELETE /api/v1/registrations/{registrationId}` (chuyển trạng thái sang `cancelled` hoặc huỷ đăng ký), `PATCH /api/v1/registrations/{registrationId}` nhận body `{"status": "confirmed"}` hoặc `{"status": "cancelled"}`.

## JSON mẫu cho chức năng tạo đăng ký

### Request (`POST /api/v1/courses/2/registrations`)

```json
{
  "memberId": 5
}
```

### Response thành công (`201 Created`)

Header: `Location: /api/v1/registrations/8`

```json
{
  "id": 8,
  "memberId": 5,
  "courseId": 2,
  "status": "pending",
  "registeredAt": "2026-12-07T02:45:00Z"
}
```

### Response lỗi trùng đăng ký (`409 Conflict`, Problem Details RFC 9457)

Header: `Content-Type: application/problem+json`

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.10",
  "title": "Duplicate registration",
  "status": 409,
  "detail": "Member 5 is already registered for course 2.",
  "instance": "/api/v1/courses/2/registrations"
}
```

## JSON mẫu cho chức năng xác nhận đăng ký

### Request (`PATCH /api/v1/registrations/8`)

```json
{
  "status": "confirmed"
}
```

### Response thành công (`200 OK`)

```json
{
  "id": 8,
  "memberId": 5,
  "courseId": 2,
  "status": "confirmed",
  "registeredAt": "2026-12-07T02:45:00Z"
}
```
