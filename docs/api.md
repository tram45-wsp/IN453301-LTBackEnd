# Thiết kế RESTful API - EduHub Mini

## 2.1. Bảng đặc tả Endpoint (`registrations`)

| Chức năng | Method | URI | Mã thành công | Các mã lỗi có thể gặp |
| :--- | :--- | :--- | :--- | :--- |
| Xem danh sách đăng ký của một khoá học | `GET` | `/api/v1/courses/{courseId}/registrations` | `200 OK` | `400 Bad Request`, `404 Not Found`, `500 Internal Server Error` |
| Tạo đăng ký | `POST` | `/api/v1/courses/{courseId}/registrations` | `201 Created` | `400 Bad Request`, `404 Not Found`, `409 Conflict`, `500 Internal Server Error` |
| Xác nhận đăng ký (`status: "confirmed"`) | `PATCH` | `/api/v1/registrations/{registrationId}` | `200 OK` | `400 Bad Request`, `404 Not Found`, `409 Conflict`, `500 Internal Server Error` |
| Huỷ đăng ký (`status: "cancelled"`) | `PATCH` | `/api/v1/registrations/{registrationId}` | `200 OK` | `400 Bad Request`, `404 Not Found`, `409 Conflict`, `500 Internal Server Error` |

## 2.2. Mẫu JSON Request và Response (Chức năng tạo đăng ký)

### Request

    POST /api/v1/courses/2/registrations
    Content-Type: application/json

    {
      "memberId": 3
    }

### Response thành công (201 Created)

    HTTP/1.1 201 Created
    Content-Type: application/json

    {
      "id": 7,
      "memberId": 3,
      "courseId": 2,
      "status": "pending"
    }

### Response lỗi trùng đăng ký (409 Conflict - RFC 9457)

    HTTP/1.1 409 Conflict
    Content-Type: application/problem+json

    {
      "type": "https://eduhub.example.com/probs/duplicate-registration",
      "title": "Duplicate Registration",
      "status": 409,
      "detail": "Thành viên có ID 3 đã đăng ký khoá học có ID 2 trước đó."
    }