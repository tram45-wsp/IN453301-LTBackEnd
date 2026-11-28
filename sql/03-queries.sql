-- (a) Họ tên thành viên và tên khóa học của các phiếu confirmed, sắp xếp theo họ tên
SELECT m.full_name, c.title
FROM registrations r
JOIN members m ON r.member_id = m.id
JOIN courses c ON r.course_id = c.id
WHERE r.status = 'confirmed'
ORDER BY m.full_name ASC;

-- (b) Số phiếu đăng ký của từng khóa học, kể cả khóa chưa có phiếu nào
-- Giải thích: Dùng LEFT JOIN thay vì INNER JOIN để giữ lại tất cả các khóa học ở bảng bên trái (courses),
-- kể cả những khóa chưa có bản ghi khớp trong registrations (khi đó COUNT(r.id) sẽ trả về 0 thay vì bị loại khỏi kết quả).
SELECT c.title, COUNT(r.id) AS so_dang_ky
FROM courses c
LEFT JOIN registrations r ON r.course_id = c.id
GROUP BY c.id, c.title
ORDER BY c.id ASC;

-- (c) Các thành viên chưa đăng ký khóa nào
SELECT m.id, m.full_name, m.email
FROM members m
LEFT JOIN registrations r ON r.member_id = m.id
WHERE r.id IS NULL;