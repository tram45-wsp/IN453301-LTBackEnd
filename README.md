# Bài tập 02 (IN4533) - EduHub Mini PostgreSQL & REST API

- **Họ và tên:** Tô Thị Bích Trâm
- **MSSV:** 0024418584
- **Lớp:** DHCNTT24A-CS
- **Học phần:** Lập trình Back End (IN4533)

---

## 1. Cấu trúc thư mục dự án

```text
IN4533-BT02-0024418584/
├── docs/
│   ├── api.md
│   ├── requests.md
│   └── images/
│       ├── 01-postgres-connect.png
│       ├── 02-sql-queries.png
│       └── 03-api-test-results.png
├── sql/
│   ├── 01-schema.sql
│   ├── 02-seed.sql
│   └── 03-queries.sql
├── src/
│   ├── EduHubApi.csproj
│   └── Program.cs
└── README.md
```

---

## 2. Cách cài đặt và kết nối PostgreSQL

### Bước 2.1: Khởi chạy PostgreSQL 17 bằng Docker
Đảm bảo **Docker Desktop** đang hoạt động, mở PowerShell và chạy lệnh sau để tải image `postgres:17`, tạo container tên `eduhub-postgres` và khởi tạo sẵn cơ sở dữ liệu `eduhub_mini`:

```powershell
docker run -d --name eduhub-postgres `
  -e POSTGRES_USER=postgres `
  -e POSTGRES_PASSWORD=<YOUR_DB_PASSWORD> `
  -e POSTGRES_DB=eduhub_mini `
  -p 5432:5432 `
  postgres:17
```

Kiểm tra trạng thái container đang hoạt động:

```powershell
docker ps
```

### Bước 2.2: Kết nối vào cơ sở dữ liệu qua `psql`
Truy cập trực tiếp vào giao diện dòng lệnh `psql` bên trong container:

```powershell
docker exec -it eduhub-postgres psql -U postgres -d eduhub_mini
```

![Kết nối PostgreSQL thành công](docs/images/01-postgres-connect.png)

---

## 3. Khởi tạo dữ liệu và truy vấn SQL

Chạy lần lượt 3 tệp SQL trong thư mục `sql/` để tạo lược đồ cơ sở dữ liệu, chèn dữ liệu mẫu và thực hiện các truy vấn kiểm tra:

1. `sql/01-schema.sql`: Tạo các bảng `members`, `courses`, `registrations` cùng các ràng buộc khóa chính, khóa ngoại, `UNIQUE`, `CHECK` và giá trị mặc định.
2. `sql/02-seed.sql`: Chèn dữ liệu mẫu cho thành viên, khóa học và phiếu đăng ký.
3. `sql/03-queries.sql`: Thực hiện các truy vấn thống kê số lượng đăng ký, danh sách thành viên theo khóa học và trạng thái đăng ký.

Lệnh nạp nhanh các tệp SQL vào container Docker (hỗ trợ chuẩn mã hóa UTF-8):

```powershell
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
Get-Content sql\01-schema.sql -Raw -Encoding UTF8 | docker exec -i eduhub-postgres psql -U postgres -d eduhub_mini
Get-Content sql\02-seed.sql -Raw -Encoding UTF8 | docker exec -i eduhub-postgres psql -U postgres -d eduhub_mini
Get-Content sql\03-queries.sql -Raw -Encoding UTF8 | docker exec -i eduhub-postgres psql -U postgres -d eduhub_mini
```

![Kết quả chạy truy vấn SQL](docs/images/02-sql-queries.png)

---

## 4. Cách cấu hình và chạy ASP.NET Core Minimal API

Dự án sử dụng **User Secrets** của .NET để quản lý chuỗi kết nối cục bộ, đảm bảo không lưu trữ mật khẩu hay thông tin xác thực trong mã nguồn hoặc kho lưu trữ GitHub.

### Bước 4.1: Cấu hình chuỗi kết nối bảo mật
Di chuyển vào thư mục `src/` và thiết lập chuỗi kết nối (thay `<YOUR_DB_PASSWORD>` bằng mật khẩu đã cấu hình ở Bước 2.1):

```powershell
cd src
dotnet user-secrets init
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=eduhub_mini;Username=postgres;Password=<YOUR_DB_PASSWORD>"
```

### Bước 4.2: Khởi chạy API server
Chạy ứng dụng ASP.NET Core Minimal API tại địa chỉ `http://localhost:5000`:

```powershell
dotnet run --urls http://localhost:5000
```

Tài liệu đặc tả chi tiết các endpoint REST API (request, response, mã trạng thái HTTP và định dạng lỗi RFC 9457) được trình bày tại [`docs/api.md`](docs/api.md).

---

## 5. Kết quả kiểm thử API

Các câu lệnh `curl` kiểm thử đầy đủ cho các kịch bản thành công (`200 OK`, `201 Created`) và xử lý lỗi (`400 Bad Request`, `404 Not Found`, `409 Conflict` theo chuẩn RFC 9457 Problem Details) được lưu tại [`docs/requests.md`](docs/requests.md).

![Kết quả kiểm thử API](docs/images/03-api-test-results(1).png)

![Kết quả kiểm thử API](docs/images/03-api-test-results(2).png)