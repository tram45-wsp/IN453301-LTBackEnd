-- sql/02-seed.sql
-- Seed data: 5 members (1 without any registration), 4 courses (1 without any registration),
-- 7 registrations covering all three statuses ('pending', 'confirmed', 'cancelled').

INSERT INTO members (full_name, email) VALUES
  ('Nguyen Van An', 'an.nguyen@eduhub.local'),
  ('Tran Thi Binh', 'binh.tran@eduhub.local'),
  ('Le Minh Chau', 'chau.le@eduhub.local'),
  ('Pham Quoc Dung', 'dung.pham@eduhub.local'),
  ('Hoang Gia Han', 'han.hoang@eduhub.local');

INSERT INTO courses (title, capacity) VALUES
  ('SQL Foundations for Backend', 25),
  ('ASP.NET Core Minimal APIs', 20),
  ('Docker and PostgreSQL Operations', 15),
  ('System Design Basics', 30);

INSERT INTO registrations (member_id, course_id, status) VALUES
  (1, 1, 'confirmed'),
  (2, 1, 'pending'),
  (1, 2, 'confirmed'),
  (3, 2, 'confirmed'),
  (4, 2, 'cancelled'),
  (2, 3, 'confirmed'),
  (3, 3, 'pending');
