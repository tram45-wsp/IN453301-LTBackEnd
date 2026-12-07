-- sql/03-queries.sql

-- (a) Full name + course title of every 'confirmed' registration, sorted by name.
SELECT m.full_name, c.title
FROM registrations r
JOIN members m ON m.id = r.member_id
JOIN courses c ON c.id = r.course_id
WHERE r.status = 'confirmed'
ORDER BY m.full_name, c.title;

-- (b) Number of registrations per course, including courses with none.
SELECT c.title, COUNT(r.id) AS so_dang_ky
FROM courses c
LEFT JOIN registrations r ON r.course_id = c.id
GROUP BY c.id, c.title
ORDER BY c.id;   -- LEFT JOIN keeps courses with zero registrations (COUNT = 0), whereas JOIN would drop them.

-- (c) Members who have not registered for any course.
SELECT m.id, m.full_name, m.email
FROM members m
LEFT JOIN registrations r ON r.member_id = m.id
WHERE r.id IS NULL
ORDER BY m.id;
