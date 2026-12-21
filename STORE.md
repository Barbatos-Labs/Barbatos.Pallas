# Barbatos Pallas

**Máy tính khoa học tính bằng số thập phân: 0.1 + 0.2 = 0.3, đúng tuyệt đối.**

Với số dấu phẩy động nhị phân (kiểu `double` mà phần lớn phần mềm dùng), 0.1 + 0.2 ra
0.30000000000000004. Barbatos Pallas tính số học bằng kiểu `decimal` của .NET, nên 0.1 + 0.2 ra đúng
0.3. Chỗ nào một kiểu số dựng sẵn sẽ lặng lẽ làm rơi chữ số, Pallas phát hiện ra.

- **Kết quả giữ dạng chính xác** khi có thể: phân số, căn, bội của π. Ví dụ 2/3 + 1 1/2 ra 13/6,
  và 10√2 + 15×3√3 ra 45√3 + 10√2.
- **sin, ln, √ và các hàm siêu việt khác** đúng khoảng 15 chữ số có nghĩa, đo đối chiếu với giá trị
  tham chiếu 40 chữ số.
- **Chức năng đối chiếu với một máy tính khoa học tham chiếu**, bằng bộ kiểm thử dựng từ chính các ví
  dụ trong sách hướng dẫn của máy đó.

## Mười ba ứng dụng

Tính toán, Số phức, Hệ cơ số, Ma trận, Vectơ, Thống kê, Phân phối, Phương trình, Bất phương trình,
Tỉ lệ, Bảng tính, Bảng giá trị (kèm đồ thị) và Hộp toán học.

- Mỗi ứng dụng có bàn phím riêng, cùng các menu CATALOG, FORMAT, STO và RCL.
- Có đạo hàm, tích phân, và kiểm tra đẳng thức, bất đẳng thức.
- Phép tính dài chạy ngầm, cửa sổ không bị treo. Bấm AC để dừng.
- Phiên làm việc, lịch sử, vị trí cửa sổ và ngôn ngữ được giữ lại cho lần mở sau.

## Mã nguồn mở

Toàn bộ mã nguồn, cả app lẫn engine tính toán, theo giấy phép MIT:
[github.com/Barbatos-Labs/Barbatos.Pallas](https://github.com/Barbatos-Labs/Barbatos.Pallas).

Lập trình viên .NET dùng được chính engine này qua hai gói NuGet `Barbatos.Pallas.Engine` và
`Barbatos.Pallas.DependencyInjection`, cho .NET 8, 9 và 10.

## Không gửi gì đi

App không kết nối mạng và không cần tài khoản. Mọi thứ nằm trên máy của bạn. Khi gặp lỗi, app ghi
báo cáo lỗi vào máy và cho bạn biết chỗ lưu. Báo cáo không được gửi đi đâu.

## Cần có

Windows 64-bit (x64). Không phải cài .NET: bộ cài đã kèm sẵn.

App có tiếng Việt và tiếng Anh.
