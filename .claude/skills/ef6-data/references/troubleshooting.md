# EF6 troubleshooting

| Triệu chứng | Nguyên nhân thường gặp | Cách xử lý |
|---|---|---|
| PMC báo `The term 'Add-Migration' is not recognized` | Package EF6 chưa cài ở project đang chọn hoặc PMC chưa nạp module | Cài `EntityFramework` vào `BRIK.Infrastructure`, khởi động lại VS, chọn *Default project* = `BRIK.Infrastructure` |
| `No migrations configuration type was found in the assembly` | Chưa `Enable-Migrations` hoặc sai `-ProjectName` | `Enable-Migrations -ProjectName BRIK.Infrastructure -StartUpProjectName BRIK -MigrationsDirectory Persistence\Migrations` |
| `No connection string named 'Default' could be found` | Startup project sai, hoặc `ConnectionStrings.config` chưa được tạo | Đặt startup project = `BRIK`; copy `ConnectionStrings.example.config` thành `ConnectionStrings.config` |
| `The configuration file 'ConnectionStrings.config' could not be loaded` | `configSource` trỏ tới file không tồn tại | Tạo file. Với `configSource` file bắt buộc phải có (khác `appSettings file=`) |
| `Could not load file or assembly 'X' ... manifest definition does not match` | Thiếu/sai `bindingRedirect` trong `Web.config` (project web dùng packages.config) | Cài/cập nhật package bằng NuGet trong VS để tự sinh redirect; hoặc `Add-BindingRedirect -ProjectName BRIK` trong PMC |
| `The entity type X is not part of the model for the current context` | Configuration chưa được đăng ký / thiếu `DbSet` | `modelBuilder.Configurations.AddFromAssembly(...)`; kiểm tra class configuration có constructor public/internal không tham số |
| `EntityType 'X' has no key defined` | Lớp không phải entity bị EF quét (value object, DTO) qua navigation | `Ignore(...)` property đó; value object → `ComplexType` hoặc lưu primitive |
| Collection `internal` không được lưu | EF6 không thấy property non-public nếu không cấu hình tường minh | `HasMany(p => p.TestCaseSet)` trong configuration (Infrastructure có `InternalsVisibleTo`) |
| `The class 'X' has no parameterless constructor` | Entity thiếu constructor rỗng | Thêm `protected X() { }` |
| Navigation luôn `null` | Tắt lazy loading (cố ý) | Dùng `Include(...)` hoặc projection |
| `An entity object cannot be referenced by multiple instances of IEntityChangeTracker` / `Attaching an entity ... failed because another entity of the same type already has the same primary key` | Dùng 2 `DbContext` cho cùng entity, hoặc DbContext sống quá lâu (static/singleton) | DbContext Scoped theo request/job; không lưu entity vào Session/ViewState |
| `A second operation started on this context before a previous asynchronous operation completed` | Chạy song song nhiều query trên cùng context, hoặc gọi async không `await` | `await` tuần tự; worker dùng scope riêng cho mỗi job |
| `DbUpdateConcurrencyException` | Hai worker cập nhật cùng submission | Chủ đích của RowVersion: bỏ qua job hoặc reload |
| Migration sinh Drop + Add khi chỉ đổi tên | EF không suy ra được rename | Sửa tay thành `RenameColumn(...)` |
| `Cannot insert duplicate key row ... IX_Slug` | Vi phạm unique | Kiểm tra trước trong service (`AnyAsync`) → `Result` Conflict; vẫn bắt `DbUpdateException` phòng race |
| `LINQ to Entities does not recognize the method 'X'` | Gọi method C# không dịch sang SQL (ví dụ `ToString("P0")`, constructor DTO có tham số) | Dùng object initializer; tính toán phần còn lại sau `ToList()` khi tập dữ liệu đã nhỏ |
| `Only parameterless constructors and initializers are supported in LINQ to Entities` | `Select(x => new Dto(x.A, x.B))` | Đổi DTO đọc sang `{ get; set; }` + object initializer |
| `The specified type member 'Slug' is not supported in LINQ to Entities` | Truy vấn trên property bị `Ignore` | Truy vấn trên cột đã map (`SlugValue`) |
| `DateTime2` → `DateTime` overflow (`conversion of a datetime2 data type to a datetime data type resulted in an out-of-range value`) | Cột `datetime` nhận `DateTime.MinValue` | Áp dụng convention `datetime2` (xem templates), gán giá trị thật |
| Migration chạy được trên máy A nhưng máy B báo model changed | Snapshot `.resx` không được commit / merge conflict migration | Commit đủ 3 file. Khi 2 người cùng tạo migration: xóa migration của mình, pull, tạo lại |
| LocalDB không khởi động (`A network-related or instance-specific error`) | Instance LocalDB hỏng/chưa tạo | `sqllocaldb info`, `sqllocaldb start MSSQLLocalDB`; nếu hỏng: `sqllocaldb delete MSSQLLocalDB` rồi `sqllocaldb create MSSQLLocalDB` |
