# Hệ thống Quản lý Sự kiện (EMS)

Hệ thống Quản lý Sự kiện (EMS) được phát triển nhằm mục tiêu hỗ trợ các đơn vị tổ chức sự kiện chuyên nghiệp trong việc vận hành và điều phối các chương trình một cách quy mô và hiệu quả. Hệ thống tập trung vào việc tối ưu hóa quy trình quản lý nhân sự, đối tác và cộng tác viên, thay thế các phương thức làm việc rời rạc bằng một nền tảng kỹ thuật số tập trung, giúp tự động hóa luồng công việc từ khâu chuẩn bị đến khi kết thúc sự kiện.

Dự án này tập trung vào việc nâng cao hiệu suất vận hành thông qua việc kết nối chặt chẽ giữa ban điều hành, các đội ngũ thực hiện và các bên liên quan. Hệ thống cho phép triển khai sự kiện theo mô hình quản trị dự án hiện đại, quản lý theo các cột mốc quan trọng và chỉ số hiệu quả thay vì chỉ quản lý nhân sự cơ bản. Hơn nữa, nền tảng còn giúp chuyên nghiệp hóa đội ngũ thông qua việc chuẩn hóa quy trình tương tác, cộng tác và xử lý tình huống thực địa. Nhìn chung, hệ thống giúp tối ưu hóa chi phí vận hành, giảm thiểu sai sót và tăng cường khả năng giao tiếp giữa các bộ phận trong đơn vị tổ chức.

## Vai trò người dùng

Hệ thống xác định bốn vai trò người dùng chính với các quyền hạn và trách nhiệm chuyên biệt:

- **Admin (Quản trị hệ thống)**: Nắm quyền điều hành toàn bộ hệ thống, quản lý tài khoản người dùng, giám sát tổng thể các luồng dữ liệu, xem báo cáo tài chính toàn hệ thống và quản lý thiết bị.

- **Event Manager (Quản lý sự kiện)**: Trực tiếp thiết lập sự kiện, phân bổ nguồn lực, quản lý ngân sách, phê duyệt kế hoạch, điều phối nhân sự và giám sát tiến độ công việc.

- **Staff (Nhân viên triển khai)**: Tiếp nhận danh sách nhiệm vụ, cập nhật tiến độ công việc tại hiện trường, thực hiện check-in/check-out với GPS, báo cáo kết quả và quản lý sự cố.

- **User (Khách hàng hoặc Thành viên tham gia)**: Đăng ký tham gia sự kiện, mua vé, theo dõi lịch trình cá nhân, cập nhật hồ sơ, check-in tham dự và gửi phản hồi sau sự kiện.

## Loại sự kiện

Hệ thống hỗ trợ năm loại sự kiện chính, mỗi loại có các tính năng đặc thù:

- **Workshop (Hội thảo)**: Quản lý lịch trình chi tiết, diễn giả, phiên thảo luận và tài liệu.
- **Exhibition (Triển lãm)**: Quản lý gian hàng, nhà triển lãm, sơ đồ bố trí và không gian.
- **Sport (Thể thao)**: Quản lý đội thi đấu, lịch đấu, kết quả trận đấu và bảng xếp hạng.
- **TeamBuilding (Hoạt động đội nhóm)**: Quản lý đội nhóm, trò chơi và bảng điểm.
- **IndustrialVisit (Tham quan doanh nghiệp)**: Quản lý phương tiện vận chuyển, lộ trình và logistics.

## Chức năng cốt lõi

### 1. Quản trị tài khoản và Phân quyền
- Quản lý người dùng và phân quyền theo vai trò
- Xác thực và bảo mật thông tin
- Quản lý hồ sơ cá nhân

### 2. Quản lý Sự kiện và Dự án
- Tạo và quản lý sự kiện đa dạng theo từng loại
- Giao diện quản lý theo tab động dựa trên loại sự kiện
- Quản lý thông tin sự kiện, phòng ban, thời gian và ngân sách
- Quản lý diễn giả, nhà tài trợ và nhà triển lãm
- Quản lý file và tài liệu liên quan

### 3. Theo dõi nhiệm vụ (Task Management)
- Quản lý công việc theo mô hình Kanban
- Phân công nhiệm vụ cho nhân viên
- Theo dõi tiến độ và trạng thái công việc
- Cập nhật trạng thái công việc

### 4. Quản lý Tài chính và Ngân sách
- Quản lý ngân sách dự kiến và thực tế
- Theo dõi nguồn thu (vé, tài trợ, tài trợ)
- Quản lý chi phí chi tiết (diễn giả, giải thưởng, logistics, setup)
- Yêu cầu thanh toán và phê duyệt
- Báo cáo tài chính với biểu đồ và thống kê
- Xuất báo cáo Excel

### 5. Quản lý Tham dự (Attendance Management)
- Check-in/check-out cho nhân viên với GPS
- Theo dõi thời gian làm việc của nhân viên
- Check-in cho người tham gia sự kiện
- Quản lý đăng ký và trạng thái tham dự
- Sơ đồ ghế ngồi và quản lý vé

### 6. Quản lý Thiết bị (Equipment Management)
- Quản lý danh mục thiết bị
- Phân bổ thiết bị cho sự kiện
- Theo dõi tình trạng và bảo trì thiết bị

### 7. Quản lý Sự cố (Incident Management)
- Báo cáo và theo dõi sự cố trong sự kiện
- Xử lý và giải quyết sự cố
- Lịch sử sự cố

### 8. Hệ thống Thông báo (Notification System)
- Thông báo real-time qua SignalR
- Thông báo trong ứng dụng
- Thông báo về công việc, sự kiện và cập nhật quan trọng

### 9. Dashboard và Thống kê
- Dashboard tổng quan với các chỉ số quan trọng
- Biểu đồ xu hướng và phân tích dữ liệu
- Dashboard trực tiếp cho sự kiện đang diễn ra
- Thống kê đăng ký, tham dự và hiệu quả sự kiện

### 10. Phản hồi (Feedback System)
- Thu thập phản hồi từ người tham gia
- Đánh giá chất lượng sự kiện
- Phân tích và báo cáo phản hồi

### 11. Tính năng đặc thù theo loại sự kiện
- **Workshop**: Quản lý lịch trình phiên, diễn giả và tài liệu
- **Exhibition**: Quản lý gian hàng, nhà triển lãm và sơ đồ
- **Sport**: Quản lý đội, trận đấu, kết quả và bảng xếp hạng
- **TeamBuilding**: Quản lý đội nhóm, trò chơi và điểm số
- **IndustrialVisit**: Quản lý phương tiện, lộ trình và logistics

### 12. Báo cáo và Xuất dữ liệu
- Báo cáo tài chính chi tiết
- Báo cáo hiệu quả sự kiện
- Xuất dữ liệu ra file Excel
- Biểu đồ và phân tích trực quan

Với cấu trúc tổ chức khoa học, giao diện hiện đại và tính năng đa dạng, Hệ thống Quản lý Sự kiện (EMS) không chỉ nâng cao hiệu quả vận hành cho đơn vị tổ chức mà còn thúc đẩy một môi trường làm việc kết nối, năng động và chuyên nghiệp. Hệ thống hỗ trợ toàn bộ vòng đời của sự kiện từ khâu lập kế hoạch, chuẩn bị, triển khai đến đánh giá sau sự kiện, giúp các tổ chức quản lý sự kiện một cách chuyên nghiệp và hiệu quả.
