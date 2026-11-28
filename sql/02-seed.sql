-- Thêm 4 thành viên (thành viên id=4 sẽ không đăng ký khóa nào)
INSERT INTO members (full_name, email) VALUES
('Nguyễn Văn An', 'an.nv@example.com'),
('Trần Thị Bình', 'binh.tt@example.com'),
('Lê Hoàng Cường', 'cuong.lh@example.com'),
('Phạm Minh Dung', 'dung.pm@example.com');

-- Thêm 3 khóa học
INSERT INTO courses (title, capacity) VALUES
('Lập trình Back End với ASP.NET Core', 30),
('Cơ sở dữ liệu PostgreSQL nâng cao', 25),
('Thiết kế RESTful API thực chiến', 20);

-- Thêm 6 phiếu đăng ký (đủ 3 trạng thái: pending, confirmed, cancelled)
INSERT INTO registrations (member_id, course_id, status) VALUES
(1, 1, 'confirmed'),
(1, 2, 'pending'),
(2, 1, 'confirmed'),
(2, 3, 'cancelled'),
(3, 2, 'confirmed'),
(3, 3, 'pending');