ALTER TABLE users MODIFY COLUMN role ENUM('Admin','Staff','Student') NOT NULL DEFAULT 'Staff';
