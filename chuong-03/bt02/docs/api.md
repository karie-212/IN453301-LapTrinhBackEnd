# Thiết kế REST API — registrations

URI dùng danh từ số nhiều (`/courses`, `/registrations`), không đưa động từ vào đường dẫn; đổi trạng thái xử lý qua `PATCH` kèm body `{"status": ...}`.

| Chức năng | Method | URI | Mã thành công | Mã lỗi có thể gặp |
|---|---|---|---|---|
| Xem danh sách đăng ký của một khoá học | `GET` | `/api/v1/courses/{courseId}/registrations` | `200` | `404` (khoá học không tồn tại) |
| Tạo đăng ký | `POST` | `/api/v1/courses/{courseId}/registrations` | `201` (kèm `Location`) | `400` (`memberId` sai), `404` (thiếu khoá/thành viên), `409` (trùng đăng ký hoặc hết chỗ) |
| Xác nhận đăng ký | `PATCH` | `/api/v1/registrations/{id}` (`{"status":"confirmed"}`) | `200` | `400` (`status` sai), `404` (không thấy phiếu), `409` (phiếu đã huỷ) |
| Huỷ đăng ký | `PATCH` | `/api/v1/registrations/{id}` (`{"status":"cancelled"}`) | `200` | `400` (`status` sai), `404` (không thấy phiếu), `409` (phiếu đã huỷ) |

## JSON mẫu cho chức năng tạo đăng ký

**Request** (`POST /api/v1/courses/3/registrations`)

```json
{
  "memberId": 4
}
```

**Response thành công (`201 Created`, header `Location: /api/v1/registrations/8`)**

```json
{
  "id": 8,
  "memberId": 4,
  "courseId": 3,
  "status": "pending"
}
```

**Response lỗi trùng đăng ký (`409 Conflict`, `Content-Type: application/problem+json` theo RFC 9457)**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.10",
  "title": "Duplicate registration",
  "status": 409,
  "detail": "Member 4 has already registered for course 3."
}
```
