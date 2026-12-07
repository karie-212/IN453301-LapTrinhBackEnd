-- sql/03-queries.sql (starter)

-- (a) Thành viên và tên khoá học có trạng thái 'confirmed', sắp xếp theo họ tên
SELECT m.full_name, c.title
FROM registrations r
JOIN members m ON m.id = r.member_id
JOIN courses c ON c.id = r.course_id
WHERE r.status = 'confirmed'
ORDER BY m.full_name;

-- (b) Số lượng đăng ký của mỗi khoá học, kể cả khoá chưa có đăng ký nào
SELECT c.title, COUNT(r.id) AS so_dang_ky
FROM courses c
LEFT JOIN registrations r ON r.course_id = c.id
GROUP BY c.id, c.title
ORDER BY c.id;   -- Dùng LEFT JOIN để giữ cả khoá chưa có đăng ký nào (JOIN thường sẽ bỏ sót khoá đó)

-- (c) Thành viên chưa đăng ký khoá học nào
SELECT m.id, m.full_name
FROM members m
WHERE NOT EXISTS (SELECT 1 FROM registrations r WHERE r.member_id = m.id);
