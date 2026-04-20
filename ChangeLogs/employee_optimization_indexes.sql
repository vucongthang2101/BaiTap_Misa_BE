-- Task 3.4: Tạo index cho bảng Employee
-- Date: 2026-04-18

USE misaemployee_development;

-- 1. Unique index trên EmployeeCode
-- Vì EmployeeCode phải là duy nhất, dùng UNIQUE INDEX để đảm bảo ở tầng DB
-- Khi 2 request insert cùng lúc với cùng code, DB sẽ reject 1 cái (hỗ trợ Task 3.2)
-- Ngoài ra cũng tăng tốc truy vấn tìm theo mã: WHERE EmployeeCode = ?
CREATE UNIQUE INDEX UQ_Employee_EmployeeCode ON employee(EmployeeCode);

-- 2. Index trên DepartmentID
-- API filter theo phòng ban (Task 2.2) và JOIN lấy nhân viên theo phòng ban (Task 2.3) dùng rất nhiều
-- Không có index -> MySQL scan hết bảng Employee mỗi lần filter
-- Có index -> chỉ đọc đúng những row có DepartmentID cần tìm
CREATE INDEX IX_Employee_DepartmentID ON employee(DepartmentID);

-- 3. Index trên PositionID
-- Tương tự DepartmentID, filter theo vị trí cũng hay dùng
-- Endpoint GET /api/Employees/Position/{positionId} cần index này
CREATE INDEX IX_Employee_PositionID ON employee(PositionID);

-- 4. Index trên Gender
-- Filter theo giới tính (Task 2.2)
-- Gender chỉ có 3 giá trị (0,1,2) nên cardinality thấp
-- Nhưng khi kết hợp với các điều kiện khác thì vẫn giúp MySQL lọc nhanh hơn
CREATE INDEX IX_Employee_Gender ON employee(Gender);

-- 5. Index trên Salary
-- Filter theo khoảng lương: WHERE Salary >= ? AND Salary <= ?
-- Đây là range query nên B-Tree index rất phù hợp
CREATE INDEX IX_Employee_Salary ON employee(Salary);

-- 6. Index trên CreatedDate
-- Dùng cho filter theo ngày vào làm + ORDER BY CreatedDate DESC khi phân trang
-- Có index thì MySQL không cần filesort (sort trên disk) nữa
CREATE INDEX IX_Employee_CreatedDate ON employee(CreatedDate);

-- 7. Composite index cho truy vấn filter kết hợp
-- Khi filter nhiều điều kiện cùng lúc: phòng ban + vị trí + lương
-- MySQL chỉ dùng được 1 index cho mỗi bảng, nên composite index hiệu quả hơn
-- Thứ tự cột: DepartmentID (equality) -> PositionID (equality) -> Salary (range)
-- Đặt equality trước, range sau theo cách B-Tree hoạt động
CREATE INDEX IX_Employee_Dept_Pos_Salary ON employee(DepartmentID, PositionID, Salary);

-- Verify: chạy EXPLAIN để kiểm tra index có được dùng không
-- EXPLAIN SELECT * FROM Employee WHERE DepartmentID = 'xxx';
-- -> cột "key" phải hiển thị tên index, cột "rows" phải nhỏ hơn tổng rows
