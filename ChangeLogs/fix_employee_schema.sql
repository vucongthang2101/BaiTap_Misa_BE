-- Fix Employee schema: thêm PK, IsDeleted, base columns
-- 2026-04-18

USE misaemployee_development;

-- 1. Add PRIMARY KEY
ALTER TABLE employee ADD PRIMARY KEY (EmployeeID);

-- 2. Add IsDeleted column (required by BaseRepository queries)
ALTER TABLE employee ADD COLUMN IsDeleted BIT(1) NOT NULL DEFAULT 0 COMMENT 'Soft delete flag';

-- 3. Add BaseModel columns (CreatedBy, CreateDate, ModifiedBy, ModifiedDate)
ALTER TABLE employee ADD COLUMN CreatedBy VARCHAR(100) DEFAULT NULL COMMENT 'Người tạo';
ALTER TABLE employee ADD COLUMN CreateDate DATETIME DEFAULT NULL COMMENT 'Ngày tạo';
ALTER TABLE employee ADD COLUMN ModifiedBy VARCHAR(100) DEFAULT NULL COMMENT 'Người sửa';
ALTER TABLE employee ADD COLUMN ModifiedDate DATETIME DEFAULT NULL COMMENT 'Ngày sửa';

-- 4. Update existing Stored Procedures to handle new columns
DROP PROCEDURE IF EXISTS Proc_InsertEmployee;
DELIMITER $$
CREATE PROCEDURE Proc_InsertEmployee (
    IN v_EmployeeID char(36),
    IN v_EmployeeCode varchar(20),
    IN v_EmployeeName varchar(100),
    IN v_Gender int,
    IN v_DateOfBirth date,
    IN v_PhoneNumber varchar(50),
    IN v_Email varchar(100),
    IN v_Address varchar(255),
    IN v_DepartmentID char(36),
    IN v_PositionID char(36),
    IN v_Salary decimal(18, 4),
    IN v_CreatedDate datetime,
    IN v_CreatedBy varchar(100),
    IN v_CreateDate datetime,
    IN v_ModifiedBy varchar(100),
    IN v_ModifiedDate datetime,
    IN v_State int,
    IN v_IsDeleted bit
)
BEGIN
    -- Check duplicate code
    IF EXISTS (SELECT 1 FROM employee WHERE EmployeeCode = v_EmployeeCode) THEN
        SIGNAL SQLSTATE '45000'
        SET MESSAGE_TEXT = 'Mã nhân viên đã tồn tại';
    ELSE
        INSERT INTO employee (EmployeeID, EmployeeCode, EmployeeName, Gender, DateOfBirth,
            PhoneNumber, Email, Address, DepartmentID, PositionID, Salary, CreatedDate,
            CreatedBy, CreateDate, ModifiedBy, ModifiedDate, IsDeleted)
        VALUES (v_EmployeeID, v_EmployeeCode, v_EmployeeName, v_Gender, v_DateOfBirth,
            v_PhoneNumber, v_Email, v_Address, v_DepartmentID, v_PositionID, v_Salary, v_CreatedDate,
            v_CreatedBy, NOW(), v_ModifiedBy, v_ModifiedDate, 0);
    END IF;
END $$
DELIMITER ;

DROP PROCEDURE IF EXISTS Proc_UpdateEmployee;
DELIMITER $$
CREATE PROCEDURE Proc_UpdateEmployee (
    IN v_EmployeeID char(36),
    IN v_EmployeeCode varchar(20),
    IN v_EmployeeName varchar(100),
    IN v_Gender int,
    IN v_DateOfBirth date,
    IN v_PhoneNumber varchar(50),
    IN v_Email varchar(100),
    IN v_Address varchar(255),
    IN v_DepartmentID char(36),
    IN v_PositionID char(36),
    IN v_Salary decimal(18, 4),
    IN v_CreatedDate datetime,
    IN v_CreatedBy varchar(100),
    IN v_CreateDate datetime,
    IN v_ModifiedBy varchar(100),
    IN v_ModifiedDate datetime,
    IN v_State int,
    IN v_IsDeleted bit
)
BEGIN
    -- Check exists
    IF NOT EXISTS (SELECT 1 FROM employee WHERE EmployeeID = v_EmployeeID) THEN
        SIGNAL SQLSTATE '45000'
        SET MESSAGE_TEXT = 'Employee không tồn tại';
    END IF;

    -- Check duplicate code (except itself)
    IF EXISTS (SELECT 1 FROM employee WHERE EmployeeCode = v_EmployeeCode AND EmployeeID <> v_EmployeeID) THEN
        SIGNAL SQLSTATE '45000'
        SET MESSAGE_TEXT = 'Mã nhân viên đã tồn tại';
    END IF;

    -- Update
    UPDATE employee
    SET EmployeeCode = v_EmployeeCode,
        EmployeeName = v_EmployeeName,
        Gender = v_Gender,
        DateOfBirth = v_DateOfBirth,
        PhoneNumber = v_PhoneNumber,
        Email = v_Email,
        Address = v_Address,
        DepartmentID = v_DepartmentID,
        PositionID = v_PositionID,
        Salary = v_Salary,
        ModifiedBy = v_ModifiedBy,
        ModifiedDate = NOW()
    WHERE EmployeeID = v_EmployeeID;
END $$
DELIMITER ;

DROP PROCEDURE IF EXISTS Proc_DeleteEmployeeById;
DELIMITER $$
CREATE PROCEDURE Proc_DeleteEmployeeById (IN v_EmployeeID char(36))
BEGIN
    DELETE FROM employee WHERE EmployeeID = v_EmployeeID;
END $$
DELIMITER ;
