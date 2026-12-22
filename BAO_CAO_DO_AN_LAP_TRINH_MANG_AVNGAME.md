# BÁO CÁO ĐỒ ÁN HỌC PHẦN: LẬP TRÌNH MẠNG

**TRƯỜNG ĐẠI HỌC CÔNG NGHỆ THÔNG TIN VÀ TRUYỀN THÔNG VIỆT - HÀN**  
**KHOA KHOA HỌC MÁY TÍNH**

---

### **TÊN ĐỀ TÀI:**
## **SỬ DỤNG GIAO THỨC TCP VÀ MÔ HÌNH CLIENT - SERVER / HOST - CLIENT ĐỂ XÂY DỰNG TỰA GAME CO-OP HÀNH ĐỘNG SINH TỒN ĐỒNG ĐỘI THỜI GIAN THỰC "AVNGAME" TRÊN NỀN TẢNG UNITY VÀ C#**

- **Sinh viên thực hiện:**
  - Lê Hoàng Nam – Mã sinh viên: 24IT167
  - Nguyễn Công Đức – Mã sinh viên: 24IT340
- **Lớp sinh hoạt:** 24GT
- **Nhóm học phần:** Lập trình mạng (Nhóm 9)
- **Giảng viên hướng dẫn:** ThS. Nguyễn Thanh Cẩm

*Đà Nẵng, năm 2026*

---

## LỜI CẢM ƠN

Trong suốt quá trình học tập, nghiên cứu và hoàn thành báo cáo học phần “Lập trình mạng” với đề tài *"Sử dụng giao thức TCP và mô hình Client - Server / Host - Client để xây dựng tựa game Co-op hành động sinh tồn đồng đội thời gian thực AVNGame trên nền tảng Unity và C#"*, nhóm chúng em đã nhận được sự quan tâm, chỉ dẫn và giúp đỡ nhiệt tình từ quý thầy cô Khoa Khoa học máy tính, Trường Đại học Công nghệ Thông tin và Truyền thông Việt - Hàn (VKU) – Đại học Đà Nẵng.

Đặc biệt, nhóm chúng em xin gửi lời cảm ơn sâu sắc nhất đến **ThS. Nguyễn Thanh Cẩm** – giảng viên trực tiếp giảng dạy và hướng dẫn học phần. Thầy đã truyền đạt những nền tảng kiến thức mạng sâu rộng, định hướng phương pháp tiếp cận kỹ thuật lập trình Socket, phân tích giao thức và giải quyết các bài toán đồng bộ dữ liệu thời gian thực phức tạp, giúp nhóm từng bước hoàn thiện đồ án này.

Chúng em cũng xin gửi lời cảm ơn chân thành đến tập thể các bạn sinh viên lớp 24GT đã luôn đồng hành, trao đổi kiến thức, chia sẻ kinh nghiệm xử lý lỗi đa luồng, hỗ trợ tham gia thử nghiệm mạng nội bộ LAN trong suốt thời gian thực nghiệm dự án.

Dù đã có nhiều nỗ lực và cố gắng để áp dụng các kỹ thuật lập trình mạng chuẩn mực vào một tựa game Co-op đa người chơi thực tế, song do vốn kiến thức và kinh nghiệm thực tế còn những hạn chế nhất định, báo cáo đồ án khó tránh khỏi những thiếu sót. Nhóm chúng em rất mong nhận được những nhận xét, đóng góp quý báu từ thầy để đề tài tiếp tục được hoàn thiện và nâng cao tính ứng dụng trong tương lai.

*Chúng em xin chân thành cảm ơn!*

**Nhóm sinh viên thực hiện:**  
*Lê Hoàng Nam*  
*Nguyễn Công Đức*

---

## MỤC LỤC

- [PHẦN MỞ ĐẦU](#phần-mở-đầu)
  - [1. Lý do chọn đề tài](#1-lý-do-chọn-đề-tài)
  - [2. Mục đích và ý nghĩa đề tài](#2-mục-đích-và-ý-nghĩa-đề-tài)
  - [3. Đối tượng và phạm vi nghiên cứu](#3-đối-tượng-và-phạm-vi-nghiên-cứu)
  - [4. Phương pháp tiếp cận và nghiên cứu](#4-phương-pháp-tiếp-cận-và-nghiên-cứu)
  - [5. Kết quả dự kiến đạt được](#5-kết-quả-dự-kiến-đạt-được)
- [CHƯƠNG 1: CƠ SỞ LÝ THUYẾT VÀ CÔNG NGHỆ ÁP DỤNG](#chương-1-cơ-sở-lý-thuyết-và-công-nghệ-áp-dụng)
  - [1.1 Tổng quan về Lập trình mạng](#11-tổng-quan-về-lập-trình-mạng)
    - [1.1.1 Khái niệm cơ bản](#111-khái-niệm-cơ-bản)
    - [1.1.2 Vai trò của lập trình mạng trong trò chơi trực tuyến thời gian thực](#112-vai-trò-của-lập-trình-mạng-trong-trò-chơi-trực-tuyến-thời-gian-thực)
    - [1.1.3 Các thành phần kỹ thuật cốt lõi (IP, Port, Socket, Serialization)](#113-các-thành-phần-kỹ-thuật-cốt-lõi-ip-port-socket-serialization)
  - [1.2 Các mô hình phân tầng và kiến trúc mạng](#12-các-mô-hình-phân-tầng-và-kiến-trúc-mạng)
    - [1.2.1 Mô hình tham chiếu OSI 7 tầng](#121-mô-hình-tham-chiếu-osi-7-tầng)
    - [1.2.2 Mô hình Internet TCP/IP 4 tầng](#122-mô-hình-internet-tcpip-4-tầng)
    - [1.2.3 Mô hình Client - Server và biến thể Host - Client trong Game Co-op](#123-mô-hình-client---server-và-biến-thể-host---client-trong-game-co-op)
  - [1.3 Nghiên cứu chuyên sâu Giao thức Tầng Giao vận (Transport Layer)](#13-nghiên-cứu-chuyên-sâu-giao-thức-tầng-giao-vận-transport-layer)
    - [1.3.1 Bản chất giao thức TCP (Đặc tính hướng kết nối, Three-way Handshake)](#131-bản-chất-giao-thức-tcp-đặc-tính-hướng-kết-nối-three-way-handshake)
    - [1.3.2 Cơ chế đảm bảo tin cậy, kiểm soát luồng và chống dính gói (Framing)](#132-cơ-chế-đảm-bảo-tin-cậy-kiểm-soát-luồng-và-chống-dính-gói-framing)
    - [1.3.3 Tối ưu hóa độ trễ TCP bằng cờ NoDelay (Vô hiệu hóa thuật toán Nagle)](#133-tối-ưu-hóa-độ-trễ-tcp-bằng-cờ-nodelay-vô-hiệu-hóa-thuật-toán-nagle)
  - [1.4 Nền tảng công nghệ Unity Engine và Ngôn ngữ lập trình C#](#14-nền-tảng-công-nghệ-unity-engine-và-ngôn-ngữ-lập-trình-c)
    - [1.4.1 Tổng quan về Unity Engine và vòng đời Game Loop](#141-tổng-quan-về-unity-engine-và-vòng-đời-game-loop)
    - [1.4.2 Ngôn ngữ C# và các không gian tên System.Net.Sockets, System.Threading](#142-ngôn-ngữ-c-và-các-không-gian-tên-systemnetsockets-systemthreading)
    - [1.4.3 Kỹ thuật phân phối đa luồng (Thread Dispatching) với ConcurrentQueue](#143-kỹ-thuật-phân-phối-đa-luồng-thread-dispatching-với-concurrentqueue)
- [CHƯƠNG 2: PHÂN TÍCH VÀ THIẾT KẾ HỆ THỐNG AVNGAME](#chương-2-phân-tích-và-thiết-kế-hệ-thống-avngame)
  - [2.1 Phân tích yêu cầu bài toán và các phân hệ nghiệp vụ](#21-phân-tích-yêu-cầu-bài-toán-và-các-phân-hệ-nghiệp-vụ)
    - [2.1.1 Phân hệ Kết nối, Sảnh chờ và Lựa chọn Nhân vật (Lobby System)](#211-phân-hệ-kết-nối-sảnh-chờ-và-lựa-chọn-nhân-vật-lobby-system)
    - [2.1.2 Phân hệ Đồng bộ Vị trí và Trạng thái Di chuyển (Player Synchronization)](#212-phân-hệ-đồng-bộ-vị-trí-và-trạng-thái-di-chuyển-player-synchronization)
    - [2.1.3 Phân hệ Đồng bộ Tác vụ Chiến đấu và Kỹ năng (Combat & Skill Synchronization)](#213-phân-hệ-đồng-bộ-tác-vụ-chiến-đấu-và-kỹ-năng-combat--skill-synchronization)
    - [2.1.4 Phân hệ Đồng bộ Phương tiện Xe cộ (Vehicle Synchronization)](#214-phân-hệ-đồng-bộ-phương-tiện-xe-cộ-vehicle-synchronization)
    - [2.1.5 Phân hệ Đồng bộ Boss AI Bill Gates và Cơ chế Hồi sinh Đồng đội](#215-phân-hệ-đồng-bộ-boss-ai-bill-gates-và-cơ-chế-hồi-sinh-đồng-đội)
  - [2.2 Thiết kế kiến trúc tổng thể của hệ thống mạng](#22-thiết-kế-kiến-trúc-tổng-thể-của-hệ-thống-mạng)
    - [2.2.1 Sơ đồ tương tác phân cấp Host - Client](#221-sơ-đồ-tương-tác-phân-cấp-host---client)
    - [2.2.2 Luồng xử lý dữ liệu và vai trò giữa Host Server và Remote Client](#222-luồng-xử-lý-dữ-liệu-và-vai-trò-giữa-host-server-và-remote-client)
  - [2.3 Thiết kế Giao thức Tầng Ứng dụng (Custom Application Protocol)](#23-thiết-kế-giao-thức-tầng-ứng-dụng-custom-application-protocol)
    - [2.3.1 Cấu trúc vỏ bọc thông điệp tiêu chuẩn (NetworkEnvelope Pattern)](#231-cấu-trúc-vỏ-bọc-thông-điệp-tiêu-chuẩn-networkenvelope-pattern)
    - [2.3.2 Bảng đặc tả chi tiết danh mục gói tin nghiệp vụ (PacketType Specification)](#232-bảng-đặc-tả-chi-tiết-danh-mục-gói-tin-nghiệp-vụ-packettype-specification)
  - [2.4 Phân tích quá trình truyền thông giữa hai máy qua Mô hình OSI 7 tầng](#24-phân-tích-quá-trình-truyền-thông-giữa-hai-máy-qua-mô-hình-osi-7-tầng)
    - [2.4.1 Mô tả 4 giai đoạn vòng đời kết nối mạng trong AVNGame](#241-mô-tả-4-giai-đoạn-vòng-đời-kết-nối-mạng-trong-avngame)
    - [2.4.2 Ánh xạ toàn bộ cấu trúc mã nguồn AVNGame vào Mô hình 7 tầng OSI](#242-ánh-xạ-toàn-bộ-cấu-trúc-mã-nguồn-avngame-vào-mô-hình-7-tầng-osi)
    - [2.4.3 Phân tích quá trình Đóng gói (Encapsulation) tại máy gửi](#243-phân-tích-quá-trình-đóng-gói-encapsulation-tại-máy-gửi)
    - [2.4.4 Quá trình trung chuyển qua thiết bị mạng (Switch, Wi-Fi AP, Router)](#244-quá-trình-trung-chuyển-qua-thiết-bị-mạng-switch-wi-fi-ap-router)
    - [2.4.5 Phân tích quá trình Giải đóng gói (Decapsulation) tại máy nhận](#245-phân-tích-quá-trình-giải-đóng-gói-decapsulation-tại-máy-nhận)
- [CHƯƠNG 3: CÀI ĐẶT, THỰC NGHIỆM VÀ KẾT QUẢ ĐẠT ĐƯỢC](#chương-3-cài-đặt-thực-nghiệm-và-kết-quả-đạt-được)
  - [3.1 Môi trường triển khai và cấu hình hạ tầng mạng](#31-môi-trường-triển-khai-và-cấu-hình-hạ-tầng-mạng)
    - [3.1.1 Hạ tầng phần cứng và cấu hình thiết bị](#311-hạ-tầng-phần-cứng-và-cấu-hình-thiết-bị)
    - [3.1.2 Công cụ phát triển phần mềm và thư viện liên kết](#312-công-cụ-phát-triển-phần-mềm-và-thư-viện-liên-kết)
    - [3.1.3 Tổ chức cấu trúc thư mục mã nguồn dự án AVNGame](#313-tổ-chức-cấu-trúc-thư-mục-mã-nguồn-dự-án-avngame)
  - [3.2 Hiện thực hóa các Module lập trình mạng trọng yếu](#32-hiện-thực-hóa-các-module-lập-trình-mạng-trọng-yếu)
    - [3.2.1 Module máy chủ CoopServer](#321-module-máy-chủ-coopserver)
    - [3.2.2 Module máy khách CoopClient](#322-module-máy-khách-coopclient)
    - [3.2.3 Module điều phối CoopNetworkManager](#323-module-điều-phối-coopnetworkmanager)
    - [3.2.4 Cơ chế đồng bộ nhân vật, xe cộ và Boss](#324-cơ-chế-đồng-bộ-nhân-vật-xe-cộ-và-boss)
  - [3.3 Kịch bản vận hành thực tế và kết quả kiểm thử](#33-kịch-bản-vận-hành-thực-tế-và-kết-quả-kiểm-thử)
    - [3.3.1 Kịch bản 1: Khởi động phòng (Host) và kết nối Client qua mạng LAN](#331-kịch-bản-1-khởi-động-phòng-host-và-kết-nối-client-qua-mạng-lan)
    - [3.3.2 Kịch bản 2: Đồng bộ di chuyển, chiến đấu và tương tác xe ô tô](#332-kịch-bản-2-đồng-bộ-di-chuyển-chiến-đấu-và-tương-tác-xe-ô-tô)
    - [3.3.3 Kịch bản 3: Đấu Boss Bill Gates, kích hoạt hồi sinh đồng đội và chiến thắng](#333-kịch-bản-3-đấu-boss-bill-gates-kích-hoạt-hồi-sinh-đồng-đội-và-chiến-thắng)
    - [3.3.4 Đánh giá hiệu năng mạng và độ ổn định luồng](#334-đánh-giá-hiệu-năng-mạng-và-độ-ổn-định-luồng)
- [KẾT LUẬN VÀ HƯỚNG PHÁT TRIỂN](#kết-luận-và-hướng-phát-triển)
  - [1. Kết luận](#1-kết-luận)
    - [1.1 Về mặt kiến thức lý thuyết mạng](#11-về-mặt-kiến-thức-lý-thuyết-mạng)
    - [1.2 Về kỹ năng lập trình thực nghiệm](#12-về-kỹ-năng-lập-trình-thực-nghiệm)
    - [1.3 Các hạn chế còn tồn tại](#13-các-hạn-chế-còn-tồn-tại)
  - [2. Hướng phát triển trong tương lai](#2-hướng-phát-triển-trong-tương-lai)
- [TÀI LIỆU THAM KHẢO](#tài-liệu-tham-khảo)

---

## PHẦN MỞ ĐẦU

### 1. Lý do chọn đề tài
Trong thời đại bùng nổ của ngành công nghiệp giải trí kỹ thuật số và trò chơi điện tử, các tựa game trực tuyến nhiều người chơi (Multiplayer Games) luôn chiếm vị trí áp đảo về số lượng người dùng cũng như doanh thu toàn cầu. Khác với các trò chơi chơi đơn (Single-player) truyền thống, sức hút của trò chơi nhiều người chơi bắt nguồn từ khả năng tương tác xã hội trực tiếp, tinh thần đồng đội và trải nghiệm cạnh tranh kịch tính giữa người với người theo thời gian thực.

Trong đó, thể loại **Game Co-op (Cooperative Gameplay - Chơi phối hợp đồng đội)** mang lại giá trị trải nghiệm độc đáo: người chơi không đối đầu lẫn nhau mà cùng chung một chiến tuyến, chia sẻ trang bị, hỗ trợ kỹ năng, điều khiển phương tiện chung và phối hợp chiến thuật để vượt qua các chướng ngại vật hay đánh bại trùm cuối (Boss AI).

Tuy nhiên, việc phát triển một trò chơi Co-op thời gian thực đặt ra những thách thức rất lớn về mặt **Kỹ thuật Lập trình mạng**:
- Làm thế nào để hai máy tính ở hai vị trí địa lý khác nhau trong mạng nội bộ LAN có thể nhận diện và bắt tay thiết lập kết nối ổn định?
- Làm sao để tọa độ di chuyển, hướng quay, đòn đánh, trạng thái lượng máu (HP) và các hiệu ứng chiến đấu đặc biệt được truyền tải liên tục mà không bị sai lệch, không bị dính gói hay mất gói tin trên đường truyền?
- Làm sao để giải quyết bài toán xung đột luồng giữa luồng lắng nghe mạng ngầm (Background Thread) và luồng kết xuất đồ họa chính của Unity Engine (Main Thread)?

Xuất phát từ những đòi hỏi thực tiễn đó, nhằm vận dụng toàn diện kiến thức của học phần **Lập trình mạng**, nhóm sinh viên đã lựa chọn đề tài:  
**"Sử dụng giao thức TCP và mô hình Client - Server / Host - Client để xây dựng tựa game Co-op hành động sinh tồn đồng đội thời gian thực AVNGame trên nền tảng Unity và C#"**. Dự án không chỉ là một sản phẩm game có tính giải trí cao, mà còn là một mô hình thực nghiệm chuẩn chỉ về lập trình Socket tầng thấp, đóng gói thông điệp và điều phối hệ thống phân tán.

### 2. Mục đích và ý nghĩa đề tài
- **Làm chủ kỹ thuật lập trình Socket thuần túy (Raw Sockets):** Trực tiếp xây dựng kiến trúc mạng Client - Server hoàn toàn bằng các lớp cơ bản của .NET (`TcpListener`, `TcpClient`, `NetworkStream`) mà không phụ thuộc vào các framework cấp cao của bên thứ ba như Mirror, Photon PUN hay Netcode for GameObjects. Điều này giúp hiểu sâu sắc bản chất truyền thông ở tầng giao vận.
- **Hiện thực hóa giao thức tầng ứng dụng tùy chỉnh (Custom Application Protocol):** Thiết kế bộ quy chuẩn đóng gói theo mẫu hình `NetworkEnvelope` kết hợp chuẩn hóa JSON và cờ phân tách ký tự dòng mới `\n`, đảm bảo mọi thông điệp di chuyển, chiến đấu, đồng bộ xe cộ được tuần tự hóa và giải mã chính xác tuyệt đối.
- **Xây dựng trò chơi hành động Co-op hoàn chỉnh:** Hiện thực hóa lối chơi phối hợp 2 người chơi (nhân vật Obama và Donald Trump) với kỹ năng chiến đấu riêng biệt, hệ thống lái xe ô tô chung (Porsche/EasyCar), cơ chế cứu trợ hồi sinh đồng đội khi gục ngã (Revive System) và trận chiến với Boss AI Bill Gates.

### 3. Đối tượng và phạm vi nghiên cứu
- **Đối tượng nghiên cứu:**
  - Mô hình tham chiếu 7 tầng OSI và mô hình 4 tầng TCP/IP.
  - Giao thức hướng kết nối TCP: tiến trình bắt tay 3 bước (Three-way Handshake), cơ chế báo nhận ACK, kiểm soát luồng, cờ `NoDelay` chống trễ Nagle.
  - Kỹ thuật lập trình đa luồng (Multi-threading), lập trình bất đồng bộ (`async/await`, `Task`) và cơ chế điều phối hàng đợi an toàn luồng (`ConcurrentQueue`).
  - Hệ thống đồ họa, vật lý 3D, vòng lặp game loop và giao diện người dùng trên nền tảng Unity Engine.
- **Phạm vi của đề tài:**
  - **Hạ tầng mạng:** Triển khai và kiểm thử trong mạng cục bộ LAN (Local Area Network) thông qua Wi-Fi hoặc cáp Ethernet nội bộ, hỗ trợ kết nối qua địa chỉ IPv4 cục bộ hoặc Localhost (Loopback 127.0.0.1).
  - **Quy mô phiên chơi:** Tối ưu hóa cho phiên chơi Co-op 2 người chơi đồng thời (1 Host vừa làm Server vừa là Player 1, 1 Client là Player 2) cùng phối hợp tương tác trong màn chơi 3D.

### 4. Phương pháp tiếp cận và nghiên cứu
- **Nghiên cứu lý thuyết:** Thu thập và phân tích các chuẩn kỹ thuật quốc tế RFC (RFC 793 cho TCP, RFC 791 cho IP), tài liệu giáo trình Lập trình mạng Đại học VKU, nguyên lý hoạt động của Socket trong C#.
- **Phân tích thiết kế hệ thống:** Xây dựng sơ đồ phân tầng mạng, sơ đồ tuần tự (Sequence Diagram) cho các kịch bản kết nối, chiến đấu, lên xe, chết và hồi sinh.
- **Thực nghiệm mã nguồn và đo kiểm:** Tách biệt module mạng (`CoopNetwork`) độc lập với logic gameplay, sử dụng Wireshark và bảng Console Log để kiểm tra luồng gói tin, đánh giá độ trễ round-trip time (RTT/Ping).

### 5. Kết quả dự kiến đạt được
- **Về mặt học thuật:** Củng cố tư duy kiến trúc phân tán, nắm vững quy trình đóng gói/giải đóng gói dữ liệu qua 7 tầng mạng, làm chủ cơ chế đồng bộ trạng thái thực thể (Entity State Synchronization).
- **Về sản phẩm phần mềm:** Hoàn thiện bản dựng thực thi game AVNGame mượt mà trên hệ điều hành Windows, kết nối ổn định, phản hồi thời gian thực tức thì với độ trễ thấp, không giật lag hay treo luồng đồ họa.

---

## CHƯƠNG 1: CƠ SỞ LÝ THUYẾT VÀ CÔNG NGHỆ ÁP DỤNG

### 1.1 Tổng quan về Lập trình mạng

#### 1.1.1 Khái niệm cơ bản
Lập trình mạng (Network Programming) là lĩnh vực chuyên sâu trong kỹ thuật phần mềm, tập trung vào việc thiết kế và lập trình các phần mềm có thể giao tiếp, trao đổi dữ liệu qua lại với nhau thông qua hạ tầng mạng máy tính (LAN, MAN, WAN hoặc Internet toàn cầu). 

Bản chất cốt lõi của lập trình mạng là thiết lập kênh trao đổi thông tin giữa hai hoặc nhiều tiến trình (Process) đang thực thi độc lập trên các thiết bị phần cứng khác nhau. Để thực hiện điều này, hệ điều hành cung cấp các giao diện lập trình ứng dụng mạng (Network API) mà phổ biến nhất là giao diện **Socket**.

#### 1.1.2 Vai trò của lập trình mạng trong trò chơi trực tuyến thời gian thực
Trong các trò chơi nhiều người chơi trực tuyến, lập trình mạng là trái tim của toàn bộ hệ thống. Mọi thao tác nhấn phím di chuyển, xoay chuột, bấm chuột tấn công hay kích hoạt chiêu thức của một người chơi đều phải được chuyển hóa thành các gói tin mạng, truyền qua môi trường truyền dẫn với tốc độ mili-giây để tái hiện đồng bộ trên màn hình của người chơi khác. Một hệ thống mạng thiết kế kém sẽ dẫn đến hiện tượng trễ (lag), bóng ma (ghosting), lệch vị trí (desync) hoặc mất mát dữ liệu chiến đấu, phá vỡ hoàn toàn trải nghiệm của người dùng.

#### 1.1.3 Các thành phần kỹ thuật cốt lõi
- **Địa chỉ IP (Internet Protocol Address):** Định danh vị trí của một thiết bị phần cứng trong không gian mạng (ví dụ IPv4: `192.168.1.15`).
- **Cổng giao tiếp (Port Number):** Định danh số hiệu tiến trình phần mềm cụ thể đang lắng nghe dữ liệu trên thiết bị đó (ví dụ Port `7777` dành cho Server AVNGame). Sự kết hợp giữa IP và Port tạo thành một **Network Endpoint**.
- **Socket:** Giao diện trừu tượng tầng cao đại diện cho điểm mút của một kênh kết nối hai chiều (Full-Duplex) giữa hai máy tính.
- **Tuần tự hóa dữ liệu (Serialization):** Quá trình chuyển đổi các cấu trúc đối tượng phức tạp trong bộ nhớ RAM thành một dòng byte (Byte Stream) hoặc chuỗi văn bản (JSON/XML) để gửi qua mạng, và ngược lại (**Deserialization**).

---

### 1.2 Các mô hình phân tầng và kiến trúc mạng

#### 1.2.1 Mô hình tham chiếu OSI 7 tầng
Mô hình OSI (Open Systems Interconnection) do Tổ chức Tiêu chuẩn hóa Quốc tế (ISO) ban hành gồm 7 tầng chức năng độc lập:
1. **Tầng 1 - Vật lý (Physical Layer):** Truyền dòng bit thô qua môi trường vật lý (cáp đồng RJ45, sóng Wi-Fi).
2. **Tầng 2 - Liên kết dữ liệu (Data Link Layer):** Đóng gói bit thành Khung (Frame), kiểm soát truy nhập đường truyền dựa trên địa chỉ vật lý MAC.
3. **Tầng 3 - Mạng (Network Layer):** Định tuyến các gói tin (Packet) qua nhiều nút mạng dựa trên địa chỉ logic IP.
4. **Tầng 4 - Giao vận (Transport Layer):** Đảm bảo truyền thông đầu-cuối (End-to-End) giữa các tiến trình thông qua TCP hoặc UDP.
5. **Tầng 5 - Phiên (Session Layer):** Thiết lập, duy trì và giải phóng phiên kết nối giữa hai ứng dụng.
6. **Tầng 6 - Trình diễn (Presentation Layer):** Định dạng, mã hóa/giải mã và nén dữ liệu (ví dụ mã UTF-8, cấu trúc JSON).
7. **Tầng 7 - Ứng dụng (Application Layer):** Cung cấp giao diện trực tiếp cho các tác vụ phần mềm và tương tác người dùng.

#### 1.2.2 Mô hình Internet TCP/IP 4 tầng
Trong thực tế triển khai mạng Internet ngày nay, mô hình TCP/IP được sử dụng phổ biến với 4 tầng thu gọn:
- **Tầng Truy nhập mạng (Network Access):** Gộp tầng 1 và tầng 2 của OSI.
- **Tầng Internet (Internet Layer):** Tương đương tầng 3 OSI (giao thức IP, ICMP, ARP).
- **Tầng Giao vận (Transport Layer):** Tương đương tầng 4 OSI (giao thức TCP, UDP).
- **Tầng Ứng dụng (Application Layer):** Gộp cả ba tầng 5, 6 và 7 của OSI, chịu trách nhiệm cho toàn bộ nghiệp vụ ứng dụng và định dạng dữ liệu.

#### 1.2.3 Mô hình Client - Server và biến thể Host - Client trong Game Co-op
- **Mô hình Client - Server truyền thống:** Máy chủ Server là một máy chủ chuyên dụng (Dedicated Server) chỉ chạy logic mạng và không hiển thị giao diện đồ họa. Toàn bộ các máy trạm người chơi (Client) kết nối vào máy chủ này.
- **Mô hình Host - Client (áp dụng trong AVNGame):** Một trong các máy người chơi đóng vai trò kép: vừa là **Máy chủ (Host)** lắng nghe và điều phối kết nối, đồng thời vừa là **Người chơi số 1 (Player 1)** trực tiếp chơi game. Máy người chơi thứ hai đóng vai trò là **Máy khách (Client / Player 2)** kết nối trực tiếp đến IP của Host. Mô hình này cực kỳ lý tưởng cho thể loại game Co-op 2 người vì loại bỏ chi phí thuê máy chủ đám mây độc lập, cho phép người dùng tự tạo phòng và chơi ngay trong mạng LAN gia đình, trường học hoặc văn phòng.

---

### 1.3 Nghiên cứu chuyên sâu Giao thức Tầng Giao vận (Transport Layer)

#### 1.3.1 Bản chất giao thức TCP (Đặc tính hướng kết nối, Three-way Handshake)
Giao thức TCP (Transmission Control Protocol - RFC 793) là giao thức hoạt động tại tầng giao vận với các đặc trưng cốt lõi:
- **Hướng kết nối (Connection-oriented):** Trước khi gửi dữ liệu, hai máy tính phải hoàn thành quá trình bắt tay 3 bước (**Three-way Handshake**):
  1. **SYN:** Client gửi cờ SYN với số thứ tự khởi đầu `Seq = x`.
  2. **SYN-ACK:** Server phản hồi gói tin mang cờ SYN và ACK với số xác nhận `Ack = x + 1` và số thứ tự của riêng Server `Seq = y`.
  3. **ACK:** Client gửi gói xác nhận cuối cùng `Ack = y + 1`. Kênh truyền thông logic chính thức được mở.
- **Độ tin cậy tuyệt đối (100% Reliability):** Mọi gói tin gửi đi đều yêu cầu xác nhận ACK từ bên nhận. Nếu xảy ra hiện tượng mất mát gói do nhiễu đường truyền, TCP sẽ tự động phát hiện hết thời gian chờ (Timeout) và gửi lại gói tin đó (**Retransmission**).
- **Đảm bảo đúng thứ tự dữ liệu (In-order Delivery):** Sử dụng các số thứ tự `Sequence Number` để sắp xếp lại các phân đoạn byte về đúng trình tự ban đầu trước khi chuyển lên ứng dụng.

#### 1.3.2 Cơ chế đảm bảo tin cậy, kiểm soát luồng và chống dính gói (Framing)
Bản chất của kết nối TCP là một dòng byte liên tục (**Byte-stream**). TCP không tự định nghĩa biên giới của từng gói tin logic (gói tin của ứng dụng). Do đó, nếu hai lệnh gửi liên tiếp được phát đi nhanh, chúng có thể bị gộp chung vào một bộ đệm nhận (hiện tượng dính gói - **Packet Sticking**) hoặc một lệnh lớn bị xé làm nhiều phần (hiện tượng phân mảnh - **Packet Fragmentation**).
Để giải quyết bài toán này, trong đề tài **AVNGame**, nhóm sử dụng kỹ thuật đóng gói phân định bằng ký tự xuống dòng `\n` (**Newline-delimited Framing**). Phía gửi luôn kết thúc bản tin bằng `\n` (`StreamWriter.WriteLineAsync()`), phía nhận sử dụng bộ đọc luồng `StreamReader.ReadLineAsync()` để tách biệt chính xác từng gói tin hoàn chỉnh.

#### 1.3.3 Tối ưu hóa độ trễ TCP bằng cờ NoDelay (Vô hiệu hóa thuật toán Nagle)
Thuật toán Nagle mặc định của TCP được thiết kế để tiết kiệm băng thông mạng bằng cách gom nhiều gói tin nhỏ lại trước khi gửi. Tuy nhiên, trong game thời gian thực, điều này tạo ra độ trễ (latency/ping) không thể chấp nhận được.
Trong mã nguồn của AVNGame, nhóm đã cấu hình thuộc tính:
```csharp
tcpClient.NoDelay = true;
```
Lệnh này vô hiệu hóa hoàn toàn thuật toán Nagle, buộc tầng TCP phải gửi phân đoạn dữ liệu đi ngay lập tức khi ứng dụng phát lệnh ghi, giảm độ trễ phản hồi xuống mức thấp nhất.

---

### 1.4 Nền tảng công nghệ Unity Engine và Ngôn ngữ lập trình C#

#### 1.4.1 Tổng quan về Unity Engine và vòng đời Game Loop
Unity là công cụ phát triển trò chơi đa nền tảng mạnh mẽ hàng đầu thế giới. Trái tim của Unity là vòng lặp game loop đơn luồng chính (**Main Thread**):
- `Awake()` / `Start()`: Khởi tạo dữ liệu khi nạp cảnh (Scene).
- `Update()`: Thực thi mỗi khung hình (Frame) để xử lý logic di chuyển, bàn phím, hoạt ảnh.
- `FixedUpdate()`: Xử lý vật lý định kỳ theo thời gian cố định.
- **Hạn chế then chốt của Unity:** Hầu hết các API của Unity (như biến đổi vị trí `transform.position`, kích hoạt hoạt ảnh `animator.SetBool`, tải Scene) **bắt buộc phải thực thi trên Main Thread**. Nếu gọi từ một tiến trình mạng chạy ngầm, Unity sẽ lập tức báo lỗi nghiêm trọng `UnityException: get_transform can only be called from the main thread`.

#### 1.4.2 Ngôn ngữ C# và các không gian tên System.Net.Sockets, System.Threading
Ngôn ngữ C# cung cấp nền tảng lập trình mạng và đa luồng toàn diện:
- `System.Net.Sockets`: Chứa `TcpListener` (cho Server) và `TcpClient` (cho Client), cung cấp đối tượng `NetworkStream` để đọc/ghi dữ liệu byte.
- `System.Threading.Tasks`: Cung cấp cơ chế lập trình bất đồng bộ (`async`/`await`, `Task.Run`), giúp các vòng lặp lắng nghe mạng chạy ngầm mà không gây đóng băng (freeze) giao diện Unity.
- `System.Collections.Concurrent`: Cung cấp các cấu trúc dữ liệu an toàn luồng như `ConcurrentQueue` và `ConcurrentDictionary`.

#### 1.4.3 Kỹ thuật phân phối đa luồng (Thread Dispatching) với ConcurrentQueue
Để giải quyết triệt để rào cản giữa **Luồng mạng ngầm (Background Network Thread)** và **Luồng đồ họa chính (Unity Main Thread)**, nhóm thiết kế mẫu hình điều phối luồng (Dispatcher Pattern) thông qua hàng đợi an toàn:
```csharp
private readonly ConcurrentQueue<Action> mainThreadQueue = new ConcurrentQueue<Action>();

// Tại luồng mạng ngầm khi nhận được gói tin:
mainThreadQueue.Enqueue(() => {
    // Đoạn mã an toàn thực thi trên Unity Main Thread
    ApplyPlayerMovement(syncData);
});

// Tại hàm Update() chạy trên Unity Main Thread mỗi khung hình:
public void Update() {
    while (mainThreadQueue.TryDequeue(out Action action)) {
        action?.Invoke();
    }
}
```
Nhờ cơ chế này, toàn bộ việc đọc mạng diễn ra song song ở tốc độ cao mà không làm giảm tốc độ khung hình (FPS) của game, đồng thời dữ liệu được áp dụng an toàn vào thế giới đồ họa 3D.

---

## CHƯƠNG 2: PHÂN TÍCH VÀ THIẾT KẾ HỆ THỐNG AVNGAME

### 2.1 Phân tích yêu cầu bài toán và các phân hệ nghiệp vụ

Đề tài **AVNGame** tập trung xây dựng một trò chơi hành động sinh tồn Co-op 2 người chơi lấy bối cảnh thành phố hiện đại. Hai người chơi vào vai hai nhân vật nổi tiếng (**Barack Obama** và **Donald Trump**) cùng hợp lực chiến đấu vượt qua hệ thống giao thông nguy hiểm và đối đầu với trùm công nghệ phản diện **Bill Gates AI**.

Để hiện thực hóa trò chơi qua mạng máy tính, hệ thống được phân tách thành 5 phân hệ cốt lõi:

```
+-------------------------------------------------------------------------+
|                          HỆ THỐNG AVNGAME                               |
+-------------------------------------------------------------------------+
       |                  |                |                |
       v                  v                v                v
+---------------+  +--------------+  +-----------+  +-------------------+
| Phân hệ Sảnh  |  | Phân hệ Đồng |  | Phân hệ   |  | Phân hệ Xe cộ &   |
| chờ & Kết nối |  | bộ Di chuyển |  | Chiến đấu |  | Boss AI, Hồi sinh |
+---------------+  +--------------+  +-----------+  +-------------------+
```

#### 2.1.1 Phân hệ Kết nối, Sảnh chờ và Lựa chọn Nhân vật (Lobby System)
- Cho phép người chơi 1 chọn chế độ **Host Game** (Server tự động kích hoạt trên cổng 7777).
- Cho phép người chơi 2 chọn chế độ **Join Game**, nhập địa chỉ IP của Host.
- Quản lý việc chọn vai trò nhân vật: Một người chọn Slot 0 (Obama), người còn lại chọn Slot 1 (Trump), tránh tình trạng trùng lặp nhân vật trong cùng một ván đấu.
- Khi hai bên đã sẵn sàng, Host bấm nút **Start Game**; tín hiệu được gửi qua mạng để cả hai máy khách cùng chuyển sang màn chơi chính (`SampleScene`) một cách đồng bộ.

#### 2.1.2 Phân hệ Đồng bộ Vị trí và Trạng thái Di chuyển (Player Synchronization)
- Thu thập liên tục tọa độ không gian 3 chiều $(X, Y, Z)$ và góc xoay trục dọc ($RotY$) của nhân vật điều khiển cục bộ.
- Đồng bộ các cờ trạng thái chuyển động: Đi bộ (`isWalk`), Chạy nước rút (`isRun`), Trạng thái rút vũ khí (`isArmed`), và Trạng thái ngồi trên ô tô (`isInCar`).
- Sử dụng thuật toán nội suy làm mượt vị trí (Interpolation) tại máy đối phương để tránh hiện tượng nhân vật bị giật khựng do độ trễ truyền gói tin.

#### 2.1.3 Phân hệ Đồng bộ Tác vụ Chiến đấu và Kỹ năng (Combat & Skill Synchronization)
- Đồng bộ các đòn đánh thường (Combo Attack 1, 2, 3) và hoạt ảnh vung vũ khí.
- Đồng bộ các kỹ năng đặc biệt:
  - Nhân vật Trump: Khiên chắn năng lượng phản đòn (`TrumpBarrier`), Kỹ năng ngưng đọng thời gian (`TrumpTimeStop`).
  - Vũ khí và đòn đánh sóng phát Wi-Fi (`WifiItem`, `AttackWifi`).
- Phân định sát thương (`CombatDamageHelper`, `WeaponDamage`), cập nhật và đồng bộ điểm máu thời gian thực (`CharacterHealth`) tới cả hai người chơi.

#### 2.1.4 Phân hệ Đồng bộ Phương tiện Xe cộ (Vehicle Synchronization)
- Mô phỏng tương tác thực tế với siêu xe trong thành phố (`EasyCar`, `CarEnterExit`):
  - Khi một người chơi đến gần cửa xe và bấm phím tương tác, nhân vật sẽ ẩn đi và chuyển sang vị trí ghế lái.
  - Người chơi thứ hai có thể bước lên ghế phụ đồng hành.
  - Đồng bộ tọa độ xe, góc quay 3 trục và vận tốc vật lý (`velocityX, velocityY, velocityZ`) từ người lái chính sang toàn bộ người chơi khác.

#### 2.1.5 Phân hệ Đồng bộ Boss AI Bill Gates và Cơ chế Hồi sinh Đồng đội
- **Đồng bộ Boss AI Bill Gates:** Máy Host đóng vai trò trọng tài tối cao (Authoritative Host) tính toán trí tuệ nhân tạo của Boss (di chuyển truy đuổi mục tiêu gần nhất, vung tay cận chiến, phóng các khối cầu công nghệ `MicrosoftProjectile`, triệu hồi chướng ngại vật `BillGatesBigObstacle`), sau đó phát sóng trạng thái Boss (`BossSyncData`) cho máy Client.
- **Cơ chế Hồi sinh Đồng đội (Revive System):** Khi một người chơi cạn kiệt máu, nhân vật sẽ gục ngã (trạng thái Wasted). Đồng đội còn sống có thể tiến lại gần trong bán kính 3 mét để thực hiện hành động cứu chữa (`TeammateRevive`). Khi hoàn tất, một gói tin `reviveRevision` được kích hoạt để đưa đồng đội trở lại trận chiến. Nếu cả hai người chơi cùng gục ngã, hệ thống kích hoạt màn hình thất bại toàn đội (`TeamWastedController`).

---

### 2.2 Thiết kế kiến trúc tổng thể của hệ thống mạng

#### 2.2.1 Sơ đồ tương tác phân cấp Host - Client

```
+-----------------------------------+             +-----------------------------------+
|         MÁY 1 (MÁY CHỦ HOST)      |             |        MÁY 2 (MÁY KHÁCH CLIENT)   |
|                                   |             |                                   |
|  [ Player 1: Obama Controller ]   |             |   [ Player 2: Trump Controller ]  |
|                 ^                 |             |                 ^                 |
|                 |                 |             |                 |                 |
|        CoopNetworkManager         |             |        CoopNetworkManager         |
|                 |                 |             |                 |                 |
|                 v                 |             |                 v                 |
|           [ CoopServer ]          |             |          [ CoopClient ]           |
|        (TcpListener : 7777)       |             |          (TcpClient.NoDelay)      |
+-----------------+-----------------+             +-----------------+-----------------+
                  |                                                 ^
                  |                TCP Socket (Port 7777)           |
                  +=================================================+
                   - Gửi / Nhận chuỗi JSON + '\n' (NetworkEnvelope)
                   - 3-Way Handshake, Reliable Delivery, Auto ACK
```

#### 2.2.2 Luồng xử lý dữ liệu và vai trò giữa Host Server và Remote Client
1. **Host Server:**
   - Quản lý danh sách kết nối khách hàng (`ConcurrentDictionary<int, ClientHandler>`).
   - Đóng vai trò là "Thẩm quyền tuyệt đối" (Authority) đối với các sự kiện môi trường, vị trí xe khi không ai lái và logic điều khiển hành vi của Boss Bill Gates.
   - Khi nhận dữ liệu từ Client (ví dụ vị trí người chơi 2), Host chuyển tiếp (Broadcast) tới các client khác và áp dụng lên màn hình cục bộ.
2. **Remote Client:**
   - Là một máy khách chuyên biệt, liên tục đọc luồng byte từ mạng thông qua `StreamReader.ReadLineAsync()`.
   - Gửi vị trí và hành động chiến đấu của bản thân lên Host.
   - Nhận vị trí của Player 1 và vị trí Boss từ Host để hiển thị mượt mà trên màn hình đồ họa.

---

### 2.3 Thiết kế Giao thức Tầng Ứng dụng (Custom Application Protocol)

#### 2.3.1 Cấu trúc vỏ bọc thông điệp tiêu chuẩn (NetworkEnvelope Pattern)
Để việc phân loại gói tin diễn ra tự động và dễ mở rộng, hệ thống sử dụng một mẫu hình bọc dữ liệu chuẩn (**Envelope Pattern**) được định nghĩa trong `CoopPacket.cs`:

```csharp
[Serializable]
public class NetworkEnvelope
{
    public string type;    // Tên phân loại gói tin (tương ứng enum PacketType)
    public string payload; // Chuỗi JSON chứa dữ liệu chi tiết của gói tin

    public NetworkEnvelope(PacketType packetType, object payloadObj)
    {
        type = packetType.ToString();
        payload = JsonUtility.ToJson(payloadObj);
    }

    public T GetPayload<T>()
    {
        return JsonUtility.FromJson<T>(payload);
    }
}
```

Mỗi thông điệp khi truyền trên đường truyền mạng thực tế sẽ có dạng một chuỗi JSON thu gọn và kết thúc bằng ký tự ngắt dòng `\n`:
```json
{"type":"PlayerSync","payload":"{\"playerId\":1,\"characterSlot\":1,\"posX\":15.2,\"posY\":0.0,\"posZ\":-42.8,\"rotY\":90.5,\"isWalk\":false,\"isRun\":true,\"isArmed\":true,\"isInCar\":false,\"isDead\":false,\"currentHP\":100.0,\"maxHP\":100.0,\"reviveRevision\":0}"}\n
```

#### 2.3.2 Bảng đặc tả chi tiết danh mục gói tin nghiệp vụ (PacketType Specification)

| Mã loại gói tin (`PacketType`) | Hướng truyền | Cấu trúc dữ liệu Payload | Ý nghĩa và Nghiệp vụ mạng trong AVNGame |
| :--- | :--- | :--- | :--- |
| **`ConnectRequest`** | Client $\rightarrow$ Host | `playerName`: string<br>`preferredSlot`: int | Gửi yêu cầu gia nhập ván đấu, kèm tên định danh và nhân vật mong muốn (0 = Obama, 1 = Trump). |
| **`ConnectAccepted`** | Host $\rightarrow$ Client | `assignedPlayerId`: int<br>`assignedSlot`: int<br>`hostSlot`: int<br>`spawnX, spawnY, spawnZ`: float | Xác nhận cho phép tham gia phòng, cấp Player ID, chốt slot nhân vật và tọa độ xuất phát ban đầu. |
| **`StartGame`** | Host $\rightarrow$ Client | `sceneName`: string<br>`hostSlot`: int<br>`clientSlot`: int | Lệnh kích hoạt nạp màn chơi chính (`SampleScene`) đồng bộ trên tất cả các máy. |
| **`PlayerSync`** | Hai chiều (Bi-directional) | `playerId, characterSlot`: int<br>`posX, posY, posZ, rotY`: float<br>`isWalk, isRun, isArmed, isInCar, isDead`: bool<br>`currentHP, maxHP`: float<br>`reviveRevision`: int | Đồng bộ liên tục tọa độ 3D, góc xoay, cờ hoạt ảnh di chuyển, trạng thái lái xe, máu và trạng thái sống/chết. |
| **`CombatAction`** | Hai chiều (Bi-directional) | `playerId, characterSlot`: int<br>`actionName`: string<br>`value`: float<br>`reviveRevision`: int | Kích hoạt hiệu ứng đòn đánh (Attack1, Attack2, AttackWifi, TakeDamage) hoặc phát tín hiệu cứu hồi sinh đồng đội. |
| **`VehicleSync`** | Hai chiều (Bi-directional) | `driverPlayerId`: int<br>`posX, posY, posZ, rotX, rotY, rotZ`: float<br>`velocityX, velocityY, velocityZ`: float<br>`player0InCar, player1InCar`: bool | Đồng bộ trạng thái vật lý của siêu xe, xác định người đang cầm lái và trạng thái hai người ngồi chung trong xe. |
| **`BossSync`** | Host $\rightarrow$ Client | `posX, posY, posZ, rotY`: float<br>`actionName`: string<br>`currentHP, maxHP`: float<br>`isWalk, isAttacking`: bool | Đồng bộ tọa độ, hướng di chuyển, chiêu thức tấn công và lượng máu hiện tại của Boss Bill Gates. |
| **`Ping`** | Hai chiều | `timestamp`: long | Kiểm tra thời gian đáp ứng mạng và tính toán độ trễ mili-giây (Ping RTT). |
| **`Disconnect`** | Hai chiều | Rỗng | Báo hiệu ngắt kết nối an toàn có chủ đích để phía đối diện giải phóng tài nguyên Socket ngay lập tức. |

---

### 2.4 Phân tích quá trình truyền thông giữa hai máy qua Mô hình OSI 7 tầng

#### 2.4.1 Mô tả 4 giai đoạn vòng đời kết nối mạng trong AVNGame

1. **Giai đoạn 1: Thiết lập kênh truyền (Handshake & Connection Setup):**
   - Host khởi chạy `CoopServer`, gọi `TcpListener.Start()` trên cổng `7777`.
   - Client khởi chạy `CoopClient`, thực hiện hàm `ConnectAsync(hostIp, 7777)`.
   - Card mạng hai bên thực hiện tiến trình bắt tay 3 bước TCP (SYN $\rightarrow$ SYN-ACK $\rightarrow$ ACK).
   - Client phát gói tin `ConnectRequest`, Server xử lý và phản hồi gói `ConnectAccepted`.

2. **Giai đoạn 2: Bắt đầu ván đấu và Nạp tài nguyên (Game Initiation):**
   - Host nhấn nút Bắt đầu trên giao diện `LobbyMenuManager`.
   - Gói tin `StartGame` được gửi qua kênh TCP.
   - Bộ quản lý mạng trên cả hai máy cùng gọi `SceneManager.LoadScene("SampleScene")`, khởi tạo nhân vật tại các điểm xuất phát định sẵn.

3. **Giai đoạn 3: Vòng lặp truyền thông thời gian thực (Gameplay Synchronization Loop):**
   - Định kỳ mỗi chu kỳ khung hình (hoặc tần số mạng 20–30 Hz), các script `CoopPlayerSync`, `CoopVehicleSync`, `CoopBossSync` đóng gói dữ liệu và đẩy vào `NetworkStream`.
   - Quá trình này diễn ra song công toàn phần (Full-Duplex): hai máy liên tục truyền và nhận đồng thời các gói tin trạng thái mà không gây cản trở nhau.

4. **Giai đoạn 4: Giải phóng kết nối và Dọn dẹp tài nguyên (Teardown & Cleanup):**
   - Khi một người chơi bấm thoát hoặc ứng dụng bị đóng (`OnApplicationQuit`), đối tượng gửi gói tin `Disconnect`, kích hoạt `CancellationTokenSource.Cancel()`, đóng đối tượng `StreamReader`, `StreamWriter`, `NetworkStream` và gọi `tcpClient.Close()`.
   - Phía đối phương phát hiện kết nối đóng qua phương thức `ReadLineAsync()` trả về `null` hoặc ngoại lệ mạng, kích hoạt hàm đưa trạng thái về ngoại tuyến (`Offline`) và hiển thị cảnh báo phù hợp.

#### 2.4.2 Ánh xạ toàn bộ cấu trúc mã nguồn AVNGame vào Mô hình 7 tầng OSI

Nhằm làm sáng tỏ kiến trúc kỹ thuật của đồ án, toàn bộ các thành phần phần mềm và đối tượng C# trong dự án AVNGame được ánh xạ một cách chuẩn mực lên 7 tầng của mô hình mạng:

```
+---------------------------------------------------------------------------------------------------+
| TẦNG 7: TẦNG ỨNG DỤNG (APPLICATION LAYER)                                                         |
| - Logic điều khiển: ObamaController.cs, DonalTrumpController.cs, BillGatesAI.cs                   |
| - Đồng bộ thực thể: CoopPlayerSync.cs, CoopVehicleSync.cs, CoopBossSync.cs                        |
| - Giao diện & Trạng thái: LobbyMenuManager.cs, GameHUDManager.cs, CoopNetworkManager.cs           |
+---------------------------------------------------------------------------------------------------+
                                                 |
+---------------------------------------------------------------------------------------------------+
| TẦNG 6: TẦNG TRÌNH DIỄN (PRESENTATION LAYER)                                                      |
| - Chuyển đổi đối tượng sang cấu trúc trung gian: UnityEngine.JsonUtility.ToJson() / FromJson()    |
| - Đóng gói vỏ bọc Envelope: Lớp NetworkEnvelope trong CoopPacket.cs                               |
| - Mã hóa chuỗi ký tự thành mảng byte: System.Text.UTF8Encoding (mặc định trong StreamWriter)       |
+---------------------------------------------------------------------------------------------------+
                                                 |
+---------------------------------------------------------------------------------------------------+
| TẦNG 5: TẦNG PHIÊN (SESSION LAYER)                                                               |
| - Quản lý phiên kết nối khách hàng: Lớp ClientHandler trong CoopServer.cs                         |
| - Lưu trữ danh bạ phiên: ConcurrentDictionary<int, ClientHandler> clientHandlers                 |
| - Kiểm soát vòng đời phiên làm việc: System.Threading.CancellationTokenSource (cts)              |
+---------------------------------------------------------------------------------------------------+
                                                 |
+---------------------------------------------------------------------------------------------------+
| TẦNG 4: TẦNG GIAO VẬN (TRANSPORT LAYER)                                                           |
| - Điểm mút kết nối tin cậy: System.Net.Sockets.TcpClient, System.Net.Sockets.TcpListener          |
| - Kênh truyền dòng byte hai chiều: System.Net.Sockets.NetworkStream, StreamReader, StreamWriter   |
| - Kiểm soát trễ: tcpClient.NoDelay = true (Vô hiệu hóa Nagle), bắt tay 3 bước, ACK, Sequence Num  |
+---------------------------------------------------------------------------------------------------+
                                                 |
+---------------------------------------------------------------------------------------------------+
| TẦNG 3: TẦNG MẠNG (NETWORK LAYER)                                                                 |
| - Định vị địa chỉ logic: System.Net.IPAddress, System.Net.IPEndPoint (ví dụ IP "192.168.1.100")   |
| - Giao thức Internet Protocol (IPv4), bảng định tuyến của hệ điều hành Windows                    |
+---------------------------------------------------------------------------------------------------+
                                                 |
+---------------------------------------------------------------------------------------------------+
| TẦNG 2: TẦNG LIÊN KẾT DỮ LIỆU (DATA LINK LAYER)                                                   |
| - Trình điều khiển card mạng (NIC Driver), địa chỉ vật lý MAC                                     |
| - Đóng khung Ethernet Frame (IEEE 802.3) hoặc Wi-Fi Frame (IEEE 802.11) kèm mã kiểm lỗi FCS/CRC    |
+---------------------------------------------------------------------------------------------------+
                                                 |
+---------------------------------------------------------------------------------------------------+
| TẦNG 1: TẦNG VẬT LÝ (PHYSICAL LAYER)                                                              |
| - Môi trường truyền dẫn: Cáp xoắn đôi RJ45 Cat5e/Cat6 hoặc Sóng điện từ vô tuyến Wi-Fi 2.4/5GHz   |
| - Thiết bị phần cứng: Cổng mạng máy tính, Card Wi-Fi, Bộ phát Wi-Fi Router / Switch chuyển mạch   |
+---------------------------------------------------------------------------------------------------+
```

#### 2.4.3 Phân tích quá trình Đóng gói (Encapsulation) tại máy gửi
Khi một người chơi nhấn phím kích hoạt đòn đánh `Attack1`, dữ liệu được đóng gói tuần tự từ trên xuống dưới qua các tầng:
1. **Tầng 7 (Ứng dụng):** `ObamaController` gọi hàm tấn công. `CoopPlayerSync` tạo đối tượng `CombatActionData` với các thông số: `playerId = 0`, `actionName = "Attack1"`.
2. **Tầng 6 (Trình diễn):** Hàm `JsonUtility.ToJson()` chuyển đối tượng thành chuỗi JSON và nhúng vào `NetworkEnvelope`. Sau đó, `StreamWriter` mã hóa chuỗi ký tự kèm dấu ngắt dòng `\n` thành mảng byte chuẩn UTF-8.
3. **Tầng 5 (Phiên):** Dữ liệu được gán vào phiên làm việc xác thực tương ứng của socket hiện hành.
4. **Tầng 4 (Giao vận):** Phương thức `writer.WriteLineAsync()` đẩy mảng byte vào `NetworkStream`. Tầng TCP tiếp nhận dòng byte, gắn thêm **TCP Header** (kích thước tối thiểu 20 bytes) gồm các trường:
   - *Source Port* (Cổng ngẫu nhiên của Client, ví dụ 54321).
   - *Destination Port* (Cổng Server 7777).
   - *Sequence Number* (Số thứ tự byte).
   - *Control Flags* (Các cờ điều khiển `PSH`, `ACK` bật lên 1 để yêu cầu chuyển tiếp ngay dữ liệu lên ứng dụng).
   - *Checksum* (Mã kiểm tra tổng lỗi phân đoạn).
   Tập hợp dữ liệu này tạo thành một **TCP Segment**.
5. **Tầng 3 (Mạng):** Tầng TCP chuyển Segment xuống tầng IP của hệ điều hành. Hệ điều hành gắn thêm **IP Header** (20 bytes) gồm:
   - *Source IP* (IP máy Client, ví dụ `192.168.1.50`).
   - *Destination IP* (IP máy Host, ví dụ `192.168.1.100`).
   - *Protocol Number* = 6 (chỉ định giao thức bên trong là TCP).
   - *Time To Live (TTL)* (ví dụ 64 hoặc 128).
   Tập hợp dữ liệu tạo thành một **IP Packet**.
6. **Tầng 2 (Liên kết dữ liệu):** IP Packet được chuyển đến trình điều khiển Card mạng (Network Adapter). Tầng 2 bọc thêm **Frame Header** (chứa Source MAC, Destination MAC, EtherType `0x0800` đại diện IPv4) ở đầu và **FCS Trailer** (mã kiểm tra vòng CRC 4 bytes) ở cuối để hình thành **Ethernet/Wi-Fi Frame**.
7. **Tầng 1 (Vật lý):** Card mạng chuyển toàn bộ cấu trúc Frame thành dãy bit nhị phân (0 và 1) và biến đổi thành các xung điện áp (trên cáp mạng RJ45) hoặc tín hiệu sóng cao tần vô tuyến (qua sóng Wi-Fi) để truyền vào không gian.

Biểu thức cấu trúc PDU hoàn chỉnh trên đường truyền:
$$\text{Frame} = [\text{MAC Header}] + [\text{IP Header}] + [\text{TCP Header}] + [\text{JSON Data} + \backslash\text{n}] + [\text{FCS Trailer}]$$

#### 2.4.4 Quá trình trung chuyển qua thiết bị mạng (Switch, Wi-Fi AP, Router)
- **Tại Bộ phát Wi-Fi / Switch mạng LAN:**
  - Thiết bị thu nhận tín hiệu vật lý ở Tầng 1, chuyển thành chuỗi bit và đọc cấu trúc Frame ở Tầng 2.
  - Switch đọc địa chỉ *Destination MAC* trong Frame Header, tra cứu bảng chuyển tiếp MAC (MAC Address Table) và chuyển tiếp nguyên vẹn Frame sang cổng vật lý kết nối với máy Host mà hoàn toàn không can thiệp hay đọc nội dung gói tin bên trong.
- **Nếu khác mạng con (Subnet):** Router ở Tầng 3 sẽ bóc tách Frame Tầng 2, đọc *Destination IP* ở Tầng 3, giảm chỉ số TTL đi 1 đơn vị, tính toán lại IP Checksum, tra cứu bảng định tuyến (Routing Table) và đóng gói vào một Frame mới để chuyển tiếp tới chặng kế tiếp.

#### 2.4.5 Phân tích quá trình Giải đóng gói (Decapsulation) tại máy nhận
Khi các xung tín hiệu điện/sóng chạm vào Card mạng của máy nhận (Host), một quy trình giải nén ngược hoàn toàn từ Tầng 1 lên Tầng 7 diễn ra:
1. **Tầng 1 $\rightarrow$ Tầng 2:** Card mạng thu nhận tín hiệu, tái tạo dòng bit thành Frame. Trình điều khiển kiểm tra mã lỗi CRC trong phần FCS Trailer. Nếu gói tin bị lỗi nhiễu bit, nó bị hủy bỏ ngay lập tức. Nếu dữ liệu toàn vẹn và địa chỉ MAC đích trùng khớp với máy tính, Frame Header và Trailer bị gỡ bỏ, chuyển giao **IP Packet** lên Tầng 3.
2. **Tầng 3 (Mạng):** Module IP của hệ điều hành kiểm tra địa chỉ *Destination IP*. Xác nhận đúng là địa chỉ máy mình và trường Protocol mang giá trị 6 (TCP), hệ thống gỡ bỏ IP Header và đẩy **TCP Segment** lên Tầng 4.
3. **Tầng 4 (Giao vận):** Module TCP kiểm tra mã Checksum toàn vẹn, đọc trường *Sequence Number* để sắp xếp dữ liệu vào đúng vị trí dòng byte của phiên kết nối, tự động gửi phản hồi gói tin mang cờ **ACK** ngược lại cho máy gửi để xác nhận. Sau đó, TCP gỡ bỏ TCP Header, đưa mảng byte dữ liệu thuần vào bộ đệm nhận của `NetworkStream`.
4. **Tầng 5 & Tầng 6 (Phiên & Trình diễn):** Luồng lắng nghe nền `ClientHandler` được đánh thức bởi hàm `reader.ReadLineAsync()`. Dòng byte được giải mã từ UTF-8 thành chuỗi ký tự JSON hoàn chỉnh.
5. **Tầng 7 (Ứng dụng):** Hàm `JsonUtility.FromJson<NetworkEnvelope>()` phân tích chuỗi, nhận diện `type == "CombatAction"`. Gói tin được chuyển tiếp đến bộ điều phối `CoopNetworkManager`, đưa vào hàng đợi `mainThreadQueue`. Khi vòng lặp `Update()` của Unity chạy tới, action được rút ra (Dequeue) và kích hoạt hoạt ảnh `Attack1` cùng âm thanh vung kiếm trên mô hình nhân vật Obama của máy nhận.

---

## CHƯƠNG 3: CÀI ĐẶT, THỰC NGHIỆM VÀ KẾT QUẢ ĐẠT ĐƯỢC

### 3.1 Môi trường triển khai và cấu hình hạ tầng mạng

#### 3.1.1 Hạ tầng phần cứng và cấu hình thiết bị
Thực nghiệm của đề tài được triển khai trực tiếp trên hai máy tính cá nhân kết nối qua hạ tầng mạng nội bộ:

| Thành phần kiểm thử | Thông số kỹ thuật chi tiết | Vai trò trong hệ thống |
| :--- | :--- | :--- |
| **Máy 1 (Host Machine)** | CPU Intel Core i5 / AMD Ryzen 5, RAM 16GB, GPU GTX/RTX, Windows 11 64-bit, Card mạng Wi-Fi 6 / Realtek PCIe Gigabit | Chạy game ở chế độ Host (vừa là TCP Server lắng nghe cổng 7777, vừa điều khiển nhân vật Player 1). |
| **Máy 2 (Client Machine)** | Laptop Windows 10/11, CPU Core i5, RAM 8GB–16GB, Đồ họa tích hợp Intel Iris Xe / GPU rời | Chạy game ở chế độ Client kết nối qua mạng LAN, điều khiển nhân vật Player 2. |
| **Hạ tầng truyền dẫn** | Bộ định tuyến Wi-Fi Router băng tần 5GHz (chuẩn 802.11ac/ax) kết hợp cáp mạng LAN Cat6. Cổng giao tiếp TCP Port `7777`. | Đảm bảo băng thông kết nối ổn định, cấu hình tường lửa Windows Defender Firewall mở quyền Inbound/Outbound cho cổng 7777. |

#### 3.1.2 Công cụ phát triển phần mềm và thư viện liên kết
- **Môi trường phát triển tích hợp (IDE):** Visual Studio Community 2022.
- **Nền tảng thực thi:** .NET Standard 2.1 / .NET 6.0 tích hợp sẵn trong Unity.
- **Game Engine:** Unity Engine phiên bản LTS (Unity 6 / Unity 2022.3 LTS) với bộ kết xuất đồ họa Universal Render Pipeline (URP).
- **Thư viện mạng lõi:** `System.Net.Sockets`, `System.Threading.Tasks`, `System.Collections.Concurrent`.

#### 3.1.3 Tổ chức cấu trúc thư mục mã nguồn dự án AVNGame
Mã nguồn mạng và điều phối được tổ chức khoa học bên trong thư mục `Assets/Srcipts/`:
```
Assets/Srcipts/
├── CoopNetwork/               <--- Phân hệ cốt lõi Lập trình mạng Socket
│   ├── CoopPacket.cs          (Định nghĩa Envelope và các lớp dữ liệu truyền thông)
│   ├── CoopServer.cs          (Tiến trình máy chủ TcpListener, đa luồng, Broadcast)
│   ├── CoopClient.cs          (Tiến trình máy khách TcpClient, luồng đọc ngầm, NoDelay)
│   ├── CoopNetworkManager.cs  (Bộ điều phối Singleton kết nối mạng với Game Loop)
│   ├── CoopPlayerSync.cs      (Đồng bộ vị trí, góc quay, hoạt ảnh, lượng máu nhân vật)
│   ├── CoopVehicleSync.cs     (Đồng bộ vật lý ô tô, tài xế và hành khách trong xe)
│   └── CoopBossSync.cs        (Đồng bộ trạng thái AI và chiêu thức Boss Bill Gates)
├── GameUI/                    <--- Phân hệ Giao diện và Luật chơi
│   ├── LobbyMenuManager.cs    (Giao diện sảnh chờ, tạo Host, gia nhập, chọn slot)
│   ├── GameHUDManager.cs      (Hiển thị máu bản thân, máu đồng đội, máu Boss)
│   ├── TeammateRevive.cs      (Cơ chế cứu thương và hồi sinh đồng đội khi gục ngã)
│   ├── TeamWastedController.cs(Xử lý màn hình thua khi toàn đội tử trận)
│   └── MissionVictory.cs      (Xử lý màn hình chiến thắng khi tiêu diệt Boss)
└── Controller & AI/           <--- Phân hệ Điều khiển và Nhân vật
    ├── ObamaController.cs     (Bộ điều khiển nhân vật Obama)
    ├── DonalTrumpController.cs(Bộ điều khiển nhân vật Trump, khiên chắn, ngưng đọng thời gian)
    ├── BillGatesAI.cs         (Hành vi trí tuệ nhân tạo của Boss Bill Gates)
    └── EasyCar.cs             (Vật lý điều khiển siêu xe ô tô)
```

---

### 3.2 Hiện thực hóa các Module lập trình mạng trọng yếu

#### 3.2.1 Module máy chủ CoopServer
Lớp `CoopServer` sử dụng `TcpListener` để mở cổng và lắng nghe kết nối bất đồng bộ qua `AcceptTcpClientAsync()`. Mỗi khi một Client kết nối, Server sinh một đối tượng `ClientHandler` độc lập và đưa vào `ConcurrentDictionary`:

```csharp
public bool Start(int port = 7777)
{
    if (IsRunning) return true;
    try
    {
        Port = port;
        cts = new CancellationTokenSource();
        tcpListener = new TcpListener(IPAddress.Any, Port);
        tcpListener.Start();
        IsRunning = true;
        Task.Run(() => AcceptClientsLoop(cts.Token));
        return true;
    }
    catch (Exception ex)
    {
        Debug.LogError($"[CoopServer] Không thể khởi động Server: {ex.Message}");
        return false;
    }
}
```

Hàm phát sóng (Broadcast) gửi gói tin tới tất cả các client ngoại trừ máy gửi:
```csharp
public void Broadcast(NetworkEnvelope envelope, int excludeClientId = -1)
{
    string json = JsonUtility.ToJson(envelope);
    foreach (var kvp in clientHandlers)
    {
        if (kvp.Key != excludeClientId)
        {
            kvp.Value.SendRaw(json);
        }
    }
}
```

#### 3.2.2 Module máy khách CoopClient
Khởi tạo kết nối mạng tin cậy, bật cờ chống trễ `NoDelay = true`, và sử dụng khóa đồng bộ `sendLock` để bảo vệ tài nguyên khi gửi gói tin từ nhiều tiến trình:

```csharp
public async Task<bool> ConnectAsync(string ip, int port, string playerName, int preferredSlot)
{
    Disconnect();
    try
    {
        cts = new CancellationTokenSource();
        tcpClient = new TcpClient();
        tcpClient.NoDelay = true; // Tắt thuật toán Nagle để tối ưu độ trễ game

        await tcpClient.ConnectAsync(ip, port);
        stream = tcpClient.GetStream();
        reader = new StreamReader(stream);
        writer = new StreamWriter(stream) { AutoFlush = true };

        _ = Task.Run(() => ReceiveLoop(cts.Token));

        // Gửi gói yêu cầu gia nhập
        var req = new ConnectRequestData { playerName = playerName, preferredSlot = preferredSlot };
        SendPacket(new NetworkEnvelope(PacketType.ConnectRequest, req));
        return true;
    }
    catch (Exception ex)
    {
        Debug.LogError($"[CoopClient] Kết nối thất bại: {ex.Message}");
        return false;
    }
}
```

Vòng lặp đọc dữ liệu ngầm không gây nghẽn giao diện:
```csharp
private async Task ReceiveLoop(CancellationToken token)
{
    while (!token.IsCancellationRequested && IsConnected)
    {
        string line = await reader.ReadLineAsync();
        if (line == null) break; // Socket phía đối diện đã đóng
        HandleRawPacket(line);
    }
}
```

#### 3.2.3 Module điều phối CoopNetworkManager
Đóng vai trò cầu nối trung tâm, đăng ký toàn bộ sự kiện mạng và đẩy vào hàng đợi `mainThreadQueue` để đồng bộ an toàn với vòng đời của Unity Engine:

```csharp
void Update()
{
    if (server != null && server.IsRunning) server.Update();
    if (client != null && client.IsConnected) client.Update();
}
```

#### 3.2.4 Cơ chế đồng bộ nhân vật, xe cộ và Boss
- `CoopPlayerSync` thu thập trạng thái tọa độ và phát đi gói `PlayerSyncData`. Bên nhận kiểm tra nếu không phải nhân vật cục bộ (`!isLocalPlayer`), tọa độ sẽ được cập nhật liên tục qua hàm nội suy `Vector3.Lerp` mượt mà.
- Khi người chơi tương tác với ô tô, `CoopVehicleSync` gửi gói `VehicleSyncData` chứa vận tốc và góc quay xe, giúp cả hai máy nhìn thấy chiếc xe di chuyển chính xác trên cùng một con phố.
- `CoopBossSync` chỉ chạy logic nạp từ máy Host; mọi bước chạy, đòn đánh và lượng máu của Boss Bill Gates được gửi xuống Client, đảm bảo hai người chơi cùng nhìn thấy một đối thủ đồng nhất.

---

### 3.3 Kịch bản vận hành thực tế và kết quả kiểm thử

#### 3.3.1 Kịch bản 1: Khởi động phòng (Host) và kết nối Client qua mạng LAN
1. Người chơi 1 tại Máy 1 mở game, giao diện `LobbyMenuManager` hiển thị. Người chơi nhập tên "Host_Obama", chọn nhân vật Obama và nhấn nút **Host Game**.
2. Phía dưới nền, `CoopServer` mở lắng nghe trên cổng 7777, địa chỉ IP cục bộ (ví dụ `192.168.1.15`) được hiển thị rõ trên màn hình sảnh chờ.
3. Người chơi 2 tại Máy 2 mở game, nhập tên "Client_Trump", nhập địa chỉ IP `192.168.1.15`, chọn nhân vật Trump và nhấn **Join Game**.
4. Quá trình bắt tay TCP 3 bước hoàn tất sau chưa đầy 5 mili-giây. Màn hình sảnh chờ của cả hai bên lập tức hiển thị thông báo đã kết nối đầy đủ 2/2 người chơi. Nút **Start Game** sáng lên tại máy Host.

#### 3.3.2 Kịch bản 2: Đồng bộ di chuyển, chiến đấu và tương tác xe ô tô
1. Host nhấn **Start Game**, cả hai máy đồng loạt tải vào `SampleScene`.
2. Máy 1 điều khiển Obama chạy trên đường ray thành phố, máy 2 quan sát thấy Obama chuyển từ hoạt ảnh đứng yên (Idle) sang chạy (Run) mượt mà, không xảy ra hiện tượng dịch chuyển tức thời (teleport).
3. Người chơi 1 tiến lại gần chiếc siêu xe ô tô và bấm phím $F$, nhân vật ngồi vào ghế lái, quyền điều khiển xe được kích hoạt. Người chơi 2 bấm phím bước lên ghế phụ. Cả hai người chơi cùng ngồi trong một chiếc xe, chiếc xe di chuyển theo sự điều khiển của Player 1 và hiển thị đồng nhất ở cả 2 màn hình.

#### 3.3.3 Kịch bản 3: Đấu Boss Bill Gates, kích hoạt hồi sinh đồng đội và chiến thắng
1. Hai người chơi tiếp cận khu vực trung tâm thành phố, đoạn cắt cảnh (Cutscene) xuất hiện và Boss Bill Gates bắt đầu tấn công.
2. Boss phóng các quả cầu năng lượng `MicrosoftProjectile`. Máy 2 (nhân vật Trump) kích hoạt kỹ năng `TrumpBarrier` tạo khiên chắn và tung chiêu `TrumpTimeStop` làm chậm Boss. Các hiệu ứng này được đồng bộ tức thời sang máy 1 thông qua gói `CombatAction`.
3. Trong giao tranh, Player 1 bị dính đòn và cạn máu, chuyển sang trạng thái gục ngã (Wasted). Player 2 tiến lại gần trong bán kính 3 mét và giữ phím tương tác để cứu trợ (`TeammateRevive`). Khi thanh cứu viện đầy, Player 1 được hồi sinh 50% lượng máu và tiếp tục chiến đấu.
4. Hai người chơi dồn sát thương tiêu diệt Boss. Khi máu Boss về 0, gói tin đồng bộ kích hoạt màn hình Chiến thắng toàn đội (`MissionVictory`).

#### 3.3.4 Đánh giá hiệu năng mạng và độ ổn định luồng
- **Độ trễ trung bình (Ping RTT):** Đo đạc qua gói `PingData` trong môi trường Wi-Fi LAN dao động từ **1ms đến 5ms**, gần như không thể cảm nhận sự trễ bằng mắt thường.
- **Tần số gửi gói tin:** Đạt mức tối ưu từ 20 đến 30 gói tin/giây cho mỗi thực thể di động, tiêu tốn lượng băng thông mạng cực kỳ khiêm tốn (~15–25 KB/s).
- **Tính ổn định của luồng:** Nhờ cơ chế `mainThreadQueue` và phân tách luồng nền, chỉ số khung hình (FPS) trên cả hai máy luôn duy trì ổn định ở mức 60 FPS, hoàn toàn không bị đứng hình hay nghẽn luồng xử lý đồ họa.

---

## KẾT LUẬN VÀ HƯỚNG PHÁT TRIỂN

### 1. Kết luận

#### 1.1 Về mặt kiến thức lý thuyết mạng
Đồ án đã chứng minh việc vận dụng thành công các nguyên lý cơ bản và chuyên sâu của môn học **Lập trình mạng** vào thực tế:
- Hiểu và phân tích sâu sắc mô hình 7 tầng OSI và mô hình TCP/IP thông qua việc đối chiếu trực tiếp từng dòng lệnh C# và từng gói tin truyền dẫn.
- Làm chủ nguyên lý truyền thông tin cậy của giao thức TCP, cơ chế bắt tay 3 bước, cách thức hoạt động của cờ `NoDelay` nhằm khắc phục nhược điểm về độ trễ của thuật toán Nagle.
- Nắm vững tư duy thiết kế giao thức tầng ứng dụng, phương pháp tuần tự hóa dữ liệu JSON bọc Envelope và kỹ thuật phân định gói tin bằng cờ ngắt dòng `\n`.

#### 1.2 Về kỹ năng lập trình thực nghiệm
- Xây dựng thành công kiến trúc mạng Client - Server / Host - Client từ gốc (Scratch) bằng thư viện `System.Net.Sockets`, làm chủ các lớp `TcpListener`, `TcpClient`, `NetworkStream`.
- Giải quyết bài toán đa luồng hóc búa trong lập trình game mạng: Tách biệt hoàn toàn luồng nhận tin ngầm (I/O Thread) với luồng dựng hình giao diện đồ họa chính của Unity (Main Thread) thông qua mẫu hình hàng đợi an toàn luồng `ConcurrentQueue`.
- Xử lý mượt mà và an toàn các ngoại lệ mạng (`SocketException`, ngắt kết nối đột ngột, đóng ứng dụng có chủ đích) mà không gây sập chương trình hay rò rỉ tài nguyên bộ nhớ RAM.

#### 1.3 Các hạn chế còn tồn tại
- **Môi trường kết nối:** Hiện tại trò chơi hoạt động tối ưu nhất trong phạm vi mạng cục bộ LAN hoặc mạng ảo riêng VPN (như Radmin VPN, Hamachi). Khi muốn kết nối qua Internet công cộng giữa hai người dùng khác mạng Wi-Fi, người dùng cần cấu hình chuyển tiếp cổng (Port Forwarding) hoặc cần tích hợp thêm máy chủ chuyển tiếp Relay / kỹ thuật đục lỗ NAT (NAT Punchthrough).
- **Giao thức vận chuyển thuần TCP:** Mặc dù TCP đảm bảo độ tin cậy tuyệt đối và cờ `NoDelay` đã giảm thiểu độ trễ, nhưng đối với các gói tin vị trí di chuyển với tần suất cực cao trong môi trường mạng chập chờn, TCP vẫn có khả năng bị nghẽn đầu hàng (Head-of-Line Blocking) khi xảy ra mất gói tin cục bộ.

### 2. Hướng phát triển trong tương lai
- **Kết hợp kiến trúc lai TCP/UDP (Hybrid Protocol):** Trong tương lai, hệ thống có thể nâng cấp sử dụng TCP cho các gói tin quan trọng cần sự chính xác tuyệt đối (đăng nhập, bắt đầu trận, hồi sinh, trừ máu, chết) và chuyển các gói tin tọa độ vị trí di chuyển liên tục sang giao thức **UDP** để đạt tốc độ truyền tải tối đa.
- **Tích hợp giải pháp đục lỗ NAT / Relay Server:** Triển khai một máy chủ trung gian trên điện toán đám mây (Cloud Server) để người chơi có thể dễ dàng tìm thấy nhau và kết nối qua Internet mà không cần can thiệp vào bộ định tuyến modem gia đình.
- **Mở rộng quy mô phòng chơi:** Nâng cấp hệ thống sảnh chờ để hỗ trợ phòng chơi 4 người (4-Player Co-op), bổ sung thêm các tuyến nhân vật và kho vũ khí mới.

---

## TÀI LIỆU THAM KHẢO

1. **Information Sciences Institute (Jon Postel)** – *RFC 793: Transmission Control Protocol (TCP) Specification* – Internet Engineering Task Force (IETF), 1981.  
   Link: [https://datatracker.ietf.org/doc/html/rfc793](https://datatracker.ietf.org/doc/html/rfc793)
2. **Information Sciences Institute (Jon Postel)** – *RFC 791: Internet Protocol (IP) Specification* – Internet Engineering Task Force (IETF), 1981.  
   Link: [https://datatracker.ietf.org/doc/html/rfc791](https://datatracker.ietf.org/doc/html/rfc791)
3. **Huỳnh Công Pháp** – *Giáo trình Lập trình mạng (Chương 3: Xây dựng chương trình Client-Server sử dụng giao thức TCP)* – Trường Đại học Công nghệ Thông tin và Truyền thông Việt - Hàn, Đại học Đà Nẵng, 2021.
4. **Bogdan Ciubotaru, Gabriel-Miro Muntean** – *Advanced Network Programming: Principles and Techniques - Network Application Programming with Java and C#* – Springer London, 2013.
5. **Unity Technologies** – *Unity Manual: Scripting API & Networking Concepts* – Unity Documentation, 2023.  
   Link: [https://docs.unity3d.com/Manual/index.html](https://docs.unity3d.com/Manual/index.html)
6. **Microsoft Learn** – *Asynchronous Socket Programming in .NET (`TcpClient` and `TcpListener` Class)* – Microsoft Documentation.  
   Link: [https://learn.microsoft.com/en-us/dotnet/framework/network-programming/asynchronous-server-socket-example](https://learn.microsoft.com/en-us/dotnet/framework/network-programming/asynchronous-server-socket-example)
