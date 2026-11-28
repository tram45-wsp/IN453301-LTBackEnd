# Kiểm thử API bằng CURL - EduHub Mini

## 1. Xem danh sách đăng ký của một khoá học (Dự kiến: 200 OK)

    curl -i http://localhost:5000/api/v1/courses/2/registrations

## 2. Tạo đăng ký mới (Dự kiến: 201 Created lần đầu, 409 Conflict nếu chạy lại)

    curl -i -X POST http://localhost:5000/api/v1/courses/2/registrations \
      -H "Content-Type: application/json" \
      -d '{"memberId": 3}'

## 3. Xác nhận đăng ký (Dự kiến: 200 OK)

    curl -i -X PATCH http://localhost:5000/api/v1/registrations/2 \
      -H "Content-Type: application/json" \
      -d '{"status": "confirmed"}'

## 4. Huỷ đăng ký (Dự kiến: 200 OK)

    curl -i -X PATCH http://localhost:5000/api/v1/registrations/6 \
      -H "Content-Type: application/json" \
      -d '{"status": "cancelled"}'