# Trạm Yêu Thương (PetAdoption.Web)
Đồ án website hỗ trợ tìm kiếm, đăng ký nhận nuôi thú cưng và quản lý quy trình xét duyệt cho trạm cứu hộ.
## Công nghệ sử dụng
- **Back-end:** ASP.NET Core MVC, Entity Framework Core
- **Xác thực & Phân quyền:** Cookie Authentication (`Admin`, `Staff`, `Adopter`), mã hóa mật khẩu bằng `PasswordHasher`
- **Cơ sở dữ liệu:** SQL Server (`PetAdoptionDb`)
- **Front-end:** Razor Views, Bootstrap 5, CSS tùy chỉnh (`theme-warm.css`)

## Các chức năng chính
**Người nhận nuôi (Adopter):**
- Tìm kiếm và lọc thú cưng theo loài, giới tính, khu vực.
- Xem thông tin chi tiết của từng bé và gửi yêu cầu nhận nuôi (kèm SĐT/Zalo).
- Theo dõi trạng thái đơn nhận nuôi và tự cập nhật hồ sơ cá nhân, đổi mật khẩu.

**Nhân viên trạm cứu hộ (Staff):**
- Đăng tin thú cưng mới, cập nhật thông tin, hình ảnh và trạng thái (`Available`, `Pending`, `Adopted`).
- Xem danh sách đơn đăng ký, duyệt hoặc từ chối yêu cầu nhận nuôi và liên hệ trực tiếp với người đăng ký.

**Quản trị viên (Admin):**
- Có toàn bộ quyền của nhân viên trạm cứu hộ.
- Quản lý tài khoản hệ thống: tìm kiếm theo Email, lọc vai trò, thêm tài khoản mới, sửa thông tin, phân quyền và khóa/mở khóa tài khoản.

## Cấu trúc thư mục
- `Controllers/`: Xử lý các luồng chức năng (`Account`, `Home`, `Pets`, `AdoptionRequests`, `Users`)
- `Data/`: Cấu hình `PetAdoptionContext` kết nối SQL Server
- `Models/`: Các lớp thực thể (`User`, `Pet`, `AdoptionRequest`, `Shelter`)
- `Views/`: Giao diện người dùng theo từng chức năng
- `wwwroot/`: Chứa file CSS, JS và thư mục lưu ảnh thú cưng

## Hướng dẫn cài đặt và chạy thử
1. Tải source code về máy:
   ```bash
   git clone [https://github.com/](https://github.com/)<ten-tai-khoan>/PetAdoption.Web.git
2. Mở SQL Server Management Studio (SSMS), tạo database PetAdoptionDb (hoặc chạy file PetAdoptionDb.sql nếu có đính kèm).Mở file appsettings.json (và appsettings.Development.json), sửa lại chuỗi kết nối DefaultConnection cho khớp với tên server SQL trên máy bạn:"ConnectionStrings": {
  "DefaultConnection": "Server=.;Database=PetAdoptionDb;Trusted_Connection=True;TrustServerCertificate=True;"
}
3. Tài khoản đăng nhập mẫu
- **Quản trị viên (Admin):** `admin@tramyeuthuong.vn` / `123456`
- **Nhân viên (Staff):** `staff@tramyeuthuong.vn` / `123456`
- **Người nhận nuôi (Adopter):** Có thể đăng ký trực tiếp trên trang Đăng ký của web.
