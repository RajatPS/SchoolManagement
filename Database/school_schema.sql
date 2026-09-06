-- Run this once against the existing `school` MySQL database.
CREATE TABLE IF NOT EXISTS students (
  id INT AUTO_INCREMENT PRIMARY KEY, admission_number VARCHAR(30) NOT NULL UNIQUE, full_name VARCHAR(150) NOT NULL,
  class_name VARCHAR(30) NOT NULL, section VARCHAR(10) NOT NULL, roll_number VARCHAR(30) NOT NULL,
  parent_name VARCHAR(150) NOT NULL, parent_phone VARCHAR(25) NOT NULL, parent_email VARCHAR(150) NULL,
  date_of_birth DATE NULL, status ENUM('Active','Inactive') NOT NULL DEFAULT 'Active', created_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
  INDEX ix_students_name (full_name), INDEX ix_students_class_section (class_name,section)
);

CREATE TABLE IF NOT EXISTS teachers (
  id INT AUTO_INCREMENT PRIMARY KEY, employee_id VARCHAR(30) NOT NULL UNIQUE, full_name VARCHAR(150) NOT NULL,
  phone VARCHAR(25) NOT NULL, email VARCHAR(150) NULL, subject VARCHAR(100) NOT NULL, joining_date DATE NULL,
  salary DECIMAL(10,2) NOT NULL DEFAULT 30000.00,
  qualifications VARCHAR(500) NULL, status ENUM('Active','Inactive') NOT NULL DEFAULT 'Active', created_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
  INDEX ix_teachers_name (full_name), INDEX ix_teachers_subject (subject)
);

CREATE TABLE IF NOT EXISTS fee_settings (
  id INT AUTO_INCREMENT PRIMARY KEY, class_name VARCHAR(30) NOT NULL, monthly_fee DECIMAL(10,2) NOT NULL,
  effective_from DATE NOT NULL, effective_to DATE NULL, UNIQUE KEY uq_fee_setting (class_name,effective_from)
);

CREATE TABLE IF NOT EXISTS student_fees (
  id INT AUTO_INCREMENT PRIMARY KEY, student_id INT NOT NULL, fee_month DATE NOT NULL, fee_amount DECIMAL(10,2) NOT NULL,
  paid_amount DECIMAL(10,2) NOT NULL DEFAULT 0, payment_date DATE NULL,
  status VARCHAR(50) NOT NULL DEFAULT 'Pending',
  CONSTRAINT fk_student_fees_student FOREIGN KEY (student_id) REFERENCES students(id) ON DELETE CASCADE,
  UNIQUE KEY uq_student_fee_month (student_id,fee_month), INDEX ix_student_fees_status (status)
);

CREATE TABLE IF NOT EXISTS fee_payments (
  id INT AUTO_INCREMENT PRIMARY KEY, student_fee_id INT NOT NULL, amount DECIMAL(10,2) NOT NULL, payment_date DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
  payment_method VARCHAR(50) NULL, receipt_number VARCHAR(50) NULL UNIQUE, notes VARCHAR(500) NULL,
  CONSTRAINT fk_fee_payments_fee FOREIGN KEY (student_fee_id) REFERENCES student_fees(id) ON DELETE CASCADE,
  INDEX ix_fee_payments_date (payment_date)
);

CREATE TABLE IF NOT EXISTS school_settings (
  setting_key VARCHAR(100) PRIMARY KEY, setting_value VARCHAR(255) NOT NULL, updated_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP
);
INSERT INTO school_settings(setting_key,setting_value) VALUES('AdmissionsOpen','false') ON DUPLICATE KEY UPDATE setting_key=setting_key;

CREATE TABLE IF NOT EXISTS users (
  id INT AUTO_INCREMENT PRIMARY KEY, username VARCHAR(50) NOT NULL UNIQUE, password_hash VARCHAR(255) NOT NULL,
  role ENUM('Admin','Staff') NOT NULL DEFAULT 'Staff', created_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP
);
-- Default admin: admin / admin123
INSERT IGNORE INTO users (username, password_hash, role) VALUES ('admin', 'jZae727K08KaOmKSgOaGzww/XVqGr/PKEgIMkjrcbJI=', 'Admin');
CREATE TABLE IF NOT EXISTS audit_logs (
  id INT AUTO_INCREMENT PRIMARY KEY, user_id INT NULL, action VARCHAR(100) NOT NULL, entity_type VARCHAR(50) NOT NULL,
  entity_id INT NULL, description VARCHAR(500) NULL, created_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP
);

CREATE TABLE IF NOT EXISTS contact_messages (
  id INT AUTO_INCREMENT PRIMARY KEY, name VARCHAR(150) NOT NULL, email VARCHAR(150) NOT NULL,
  message TEXT NOT NULL, created_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP
);

CREATE TABLE IF NOT EXISTS admission_exams (
  id INT AUTO_INCREMENT PRIMARY KEY, name VARCHAR(150) NOT NULL, academic_year VARCHAR(20) NOT NULL, class_name VARCHAR(30) NOT NULL,
  exam_date DATE NOT NULL, start_time TIME NOT NULL, end_time TIME NOT NULL, duration_minutes INT NOT NULL, total_marks DECIMAL(10,2) NOT NULL,
  passing_method VARCHAR(50) NOT NULL, passing_value DECIMAL(10,2) NOT NULL, available_seats INT NOT NULL,
  registration_start DATETIME NOT NULL, registration_end DATETIME NOT NULL, result_declaration_datetime DATETIME NULL,
  allow_late_entry BOOLEAN NOT NULL DEFAULT 0, late_entry_window_minutes INT NOT NULL DEFAULT 0, answer_key_release_datetime DATETIME NULL,
  status ENUM('Active', 'Inactive') NOT NULL DEFAULT 'Active', created_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP
);

CREATE TABLE IF NOT EXISTS exam_applications (
  id INT AUTO_INCREMENT PRIMARY KEY, student_id INT NOT NULL, exam_id INT NOT NULL, application_number VARCHAR(50) NOT NULL UNIQUE,
  status ENUM('Registered', 'ExamScheduled', 'ExamCompleted', 'ResultPending', 'Qualified', 'NotQualified', 'AdmissionOffered', 'Accepted', 'Declined', 'Expired', 'Withdrawn', 'Waitlisted', 'Enrolled') NOT NULL DEFAULT 'Registered',
  created_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
  CONSTRAINT fk_exam_app_student FOREIGN KEY (student_id) REFERENCES students(id),
  CONSTRAINT fk_exam_app_exam FOREIGN KEY (exam_id) REFERENCES admission_exams(id)
);

CREATE TABLE IF NOT EXISTS exam_attempts (
  id INT AUTO_INCREMENT PRIMARY KEY, application_id INT NOT NULL UNIQUE, start_time DATETIME NULL, end_time DATETIME NULL, submission_time DATETIME NULL,
  attempt_status VARCHAR(50) NOT NULL DEFAULT 'Pending', marks_obtained DECIMAL(10,2) NULL, percentage DECIMAL(5,2) NULL, exam_rank INT NULL,
  CONSTRAINT fk_exam_attempt_app FOREIGN KEY (application_id) REFERENCES exam_applications(id) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS admission_offers (
  id INT AUTO_INCREMENT PRIMARY KEY, application_id INT NOT NULL, offer_date DATETIME NOT NULL, expiry_date DATETIME NOT NULL,
  status ENUM('Offered', 'Accepted', 'Declined', 'Expired', 'Withdrawn', 'ConvertedToAdmission') NOT NULL DEFAULT 'Offered',
  accepted_date DATETIME NULL, declined_date DATETIME NULL, withdrawal_date DATETIME NULL, reason VARCHAR(500) NULL,
  CONSTRAINT fk_admission_offer_app FOREIGN KEY (application_id) REFERENCES exam_applications(id) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS exam_questions (
  id INT AUTO_INCREMENT PRIMARY KEY, exam_id INT NOT NULL, question_text TEXT NOT NULL, question_type VARCHAR(50) NOT NULL DEFAULT 'SingleMCQ',
  option_a VARCHAR(500) NOT NULL, option_b VARCHAR(500) NOT NULL, option_c VARCHAR(500) NOT NULL, option_d VARCHAR(500) NOT NULL,
  correct_option CHAR(1) NOT NULL, marks DECIMAL(5,2) NOT NULL DEFAULT 1.0, difficulty VARCHAR(50) NULL, order_index INT NOT NULL DEFAULT 0,
  CONSTRAINT fk_exam_question_exam FOREIGN KEY (exam_id) REFERENCES admission_exams(id) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS exam_student_answers (
  id INT AUTO_INCREMENT PRIMARY KEY, attempt_id INT NOT NULL, question_id INT NOT NULL, selected_option CHAR(1) NOT NULL,
  is_correct BOOLEAN NOT NULL DEFAULT 0, marks_awarded DECIMAL(5,2) NOT NULL DEFAULT 0.0,
  CONSTRAINT fk_student_answer_attempt FOREIGN KEY (attempt_id) REFERENCES exam_attempts(id) ON DELETE CASCADE,
  CONSTRAINT fk_student_answer_question FOREIGN KEY (question_id) REFERENCES exam_questions(id) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS payment_transactions (
    id INT AUTO_INCREMENT PRIMARY KEY,
    student_id INT NULL,
    application_id INT NULL,
    razorpay_order_id VARCHAR(100) NOT NULL,
    razorpay_payment_id VARCHAR(100) NULL,
    amount DECIMAL(10,2) NOT NULL,
    currency VARCHAR(10) NOT NULL DEFAULT 'INR',
    payment_purpose VARCHAR(500) NOT NULL,
    status VARCHAR(50) NOT NULL DEFAULT 'Pending',
    signature VARCHAR(255) NULL,
    failure_reason VARCHAR(255) NULL,
    created_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    paid_at DATETIME NULL,
    reference_id VARCHAR(255) NULL,
    INDEX ix_razorpay_order (razorpay_order_id)
);

CREATE TABLE IF NOT EXISTS staff_members (
    id INT AUTO_INCREMENT PRIMARY KEY,
    employee_id VARCHAR(30) NOT NULL UNIQUE,
    full_name VARCHAR(150) NOT NULL,
    phone VARCHAR(25) NOT NULL,
    email VARCHAR(150) NULL,
    department VARCHAR(100) NOT NULL DEFAULT 'Administration',
    designation VARCHAR(100) NOT NULL DEFAULT 'Staff Member',
    joining_date DATE NOT NULL,
    salary DECIMAL(10,2) NOT NULL DEFAULT 20000.00,
    status ENUM('Active','Inactive') NOT NULL DEFAULT 'Active',
    created_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    INDEX ix_staff_name (full_name),
    INDEX ix_staff_status (status)
);

CREATE TABLE IF NOT EXISTS salary_cycles (
    id INT AUTO_INCREMENT PRIMARY KEY,
    employee_id INT NOT NULL,
    employee_type ENUM('Teacher','Staff') NOT NULL,
    period_start DATE NOT NULL,
    period_end DATE NOT NULL,
    due_date DATE NOT NULL,
    gross_salary DECIMAL(12,2) NOT NULL,
    deductions DECIMAL(12,2) NOT NULL DEFAULT 0.00,
    adjustments DECIMAL(12,2) NOT NULL DEFAULT 0.00,
    net_salary DECIMAL(12,2) NOT NULL,
    paid_amount DECIMAL(12,2) NOT NULL DEFAULT 0.00,
    status VARCHAR(50) NOT NULL DEFAULT 'Due',
    notes VARCHAR(500) NULL,
    created_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
    UNIQUE KEY uq_emp_cycle (employee_type, employee_id, period_start),
    INDEX ix_salary_cycle_due (due_date, status),
    INDEX ix_salary_cycle_emp (employee_type, employee_id)
);

CREATE TABLE IF NOT EXISTS salary_payments (
    id INT AUTO_INCREMENT PRIMARY KEY,
    salary_cycle_id INT NOT NULL,
    employee_id INT NOT NULL,
    employee_type ENUM('Teacher','Staff') NOT NULL,
    amount DECIMAL(12,2) NOT NULL,
    payment_method VARCHAR(50) NOT NULL DEFAULT 'Bank Transfer',
    transaction_reference VARCHAR(100) NULL,
    payment_status VARCHAR(50) NOT NULL DEFAULT 'Paid',
    payment_date DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    notes VARCHAR(500) NULL,
    created_by VARCHAR(100) NULL,
    created_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT fk_salary_payments_cycle FOREIGN KEY (salary_cycle_id) REFERENCES salary_cycles(id) ON DELETE CASCADE,
    INDEX ix_salary_payments_date (payment_date),
    INDEX ix_salary_payments_emp (employee_type, employee_id)
);

CREATE TABLE IF NOT EXISTS salary_history (
    id INT AUTO_INCREMENT PRIMARY KEY,
    employee_id INT NOT NULL,
    employee_type ENUM('Teacher','Staff') NOT NULL,
    salary_amount DECIMAL(12,2) NOT NULL,
    effective_from DATE NOT NULL,
    effective_to DATE NULL,
    notes VARCHAR(500) NULL,
    created_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    INDEX ix_salary_history_emp (employee_type, employee_id)
);

CREATE TABLE IF NOT EXISTS employee_bank_accounts (
    id INT AUTO_INCREMENT PRIMARY KEY,
    employee_type ENUM('Teacher','Staff') NOT NULL,
    employee_id INT NOT NULL,
    account_holder_name VARCHAR(150) NOT NULL,
    account_number VARCHAR(50) NOT NULL,
    ifsc_code VARCHAR(20) NOT NULL,
    bank_name VARCHAR(150) NOT NULL,
    account_type VARCHAR(50) NOT NULL DEFAULT 'Savings',
    is_verified TINYINT(1) NOT NULL DEFAULT 1,
    is_active TINYINT(1) NOT NULL DEFAULT 1,
    created_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
    UNIQUE KEY uq_emp_bank (employee_type, employee_id),
    INDEX idx_emp_bank_lookup (employee_type, employee_id)
);


