# Lệnh kiểm thử API (curl)

Chạy các lệnh dưới đây trong **Git Bash** sau khi API chạy ở `http://localhost:5000` (đã nạp `sql/01-schema.sql` và `sql/02-seed.sql`). Thêm `-i` để xem mã trạng thái và header.

```bash
# 1. Xem danh sách đăng ký của khoá 2 — kỳ vọng: 200 OK
curl -i http://localhost:5000/api/v1/courses/2/registrations

# 2. Tạo đăng ký (thành viên 4 vào khoá 3) — kỳ vọng: 201 Created + header Location
curl -i -X POST http://localhost:5000/api/v1/courses/3/registrations \
     -H "Content-Type: application/json" -d '{"memberId": 4}'

# 3. Tạo đăng ký trùng (chạy lại lệnh 2) — kỳ vọng: 409 Conflict (application/problem+json)
curl -i -X POST http://localhost:5000/api/v1/courses/3/registrations \
     -H "Content-Type: application/json" -d '{"memberId": 4}'

# 4. Xác nhận phiếu đăng ký số 2 — kỳ vọng: 200 OK
curl -i -X PATCH http://localhost:5000/api/v1/registrations/2 \
     -H "Content-Type: application/json" -d '{"status": "confirmed"}'

# 5. Huỷ phiếu đăng ký số 2 — kỳ vọng: 200 OK
curl -i -X PATCH http://localhost:5000/api/v1/registrations/2 \
     -H "Content-Type: application/json" -d '{"status": "cancelled"}'

# 6. Xác nhận lại phiếu đã huỷ (phiếu 4 trong seed) — kỳ vọng: 409 Conflict
curl -i -X PATCH http://localhost:5000/api/v1/registrations/4 \
     -H "Content-Type: application/json" -d '{"status": "confirmed"}'

# 7. Khoá học không tồn tại — kỳ vọng: 404 Not Found
curl -i http://localhost:5000/api/v1/courses/99/registrations

# 8. memberId không hợp lệ — kỳ vọng: 400 Bad Request
curl -i -X POST http://localhost:5000/api/v1/courses/3/registrations \
     -H "Content-Type: application/json" -d '{"memberId": 0}'
```
