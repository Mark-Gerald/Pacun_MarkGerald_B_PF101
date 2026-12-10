-- phpMyAdmin SQL Dump
-- version 5.2.1
-- https://www.phpmyadmin.net/
--
-- Host: 127.0.0.1
-- Generation Time: Dec 10, 2026 at 10:38 AM
-- Server version: 10.4.32-MariaDB
-- PHP Version: 8.2.12

SET SQL_MODE = "NO_AUTO_VALUE_ON_ZERO";
START TRANSACTION;
SET time_zone = "+00:00";


/*!40101 SET @OLD_CHARACTER_SET_CLIENT=@@CHARACTER_SET_CLIENT */;
/*!40101 SET @OLD_CHARACTER_SET_RESULTS=@@CHARACTER_SET_RESULTS */;
/*!40101 SET @OLD_COLLATION_CONNECTION=@@COLLATION_CONNECTION */;
/*!40101 SET NAMES utf8mb4 */;

--
-- Database: `student_management_db`
--

-- --------------------------------------------------------

--
-- Table structure for table `library_books`
--

CREATE TABLE `library_books` (
  `id` int(11) NOT NULL,
  `title` varchar(150) NOT NULL,
  `author` varchar(100) NOT NULL,
  `category` varchar(50) NOT NULL,
  `isbn` varchar(20) DEFAULT NULL,
  `quantity` int(11) NOT NULL,
  `available_copies` int(11) NOT NULL
) ;

--
-- Dumping data for table `library_books`
--

INSERT INTO `library_books` (`id`, `title`, `author`, `category`, `isbn`, `quantity`, `available_copies`) VALUES
(1, 'Introduction to Visual Basic .NET', 'Ramon Villanueva', 'Programming', '978-1-00000-001-1', 5, 4),
(2, 'Object-Oriented Programming Basics', 'Elena Garcia', 'Programming', '978-1-00000-002-8', 4, 4),
(3, 'Database Design for Beginners', 'Carlos Mendoza', 'Computer Science', '978-1-00000-003-5', 3, 2),
(4, 'Data Structures Made Simple', 'Ana Lim', 'Computer Science', '978-1-00000-004-2', 3, 3),
(5, 'The Student Success Handbook', 'Paolo Santos', 'Non-Fiction', '978-1-00000-005-9', 6, 6),
(6, 'Discrete Mathematics Essentials', 'Grace Tan', 'Mathematics', '978-1-00000-006-6', 2, 2),
(7, 'A Short History of Computing', 'Miguel Cruz', 'History', '978-1-00000-007-3', 2, 2),
(8, 'Mysteries of the Old Library', 'Isabel Navarro', 'Fiction', '978-1-00000-008-0', 4, 4);

-- --------------------------------------------------------

--
-- Table structure for table `library_borrow_transactions`
--

CREATE TABLE `library_borrow_transactions` (
  `id` int(11) NOT NULL,
  `member_id` int(11) NOT NULL,
  `book_id` int(11) NOT NULL,
  `borrow_date` date NOT NULL,
  `due_date` date NOT NULL,
  `return_date` date DEFAULT NULL,
  `status` varchar(10) NOT NULL DEFAULT 'Borrowed'
) ;

--
-- Dumping data for table `library_borrow_transactions`
--

INSERT INTO `library_borrow_transactions` (`id`, `member_id`, `book_id`, `borrow_date`, `due_date`, `return_date`, `status`) VALUES
(1, 1, 1, '2026-12-07', '2026-12-14', NULL, 'Borrowed'),
(2, 2, 3, '2026-11-20', '2026-12-04', NULL, 'Borrowed'),
(3, 3, 5, '2026-11-25', '2026-12-02', '2026-11-30', 'Returned');

-- --------------------------------------------------------

--
-- Table structure for table `library_members`
--

CREATE TABLE `library_members` (
  `id` int(11) NOT NULL,
  `full_name` varchar(120) NOT NULL,
  `contact_number` varchar(30) NOT NULL,
  `email` varchar(120) NOT NULL,
  `registration_date` date NOT NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;

--
-- Dumping data for table `library_members`
--

INSERT INTO `library_members` (`id`, `full_name`, `contact_number`, `email`, `registration_date`) VALUES
(1, 'Maria Santos', '0917 123 4567', 'maria.santos@example.com', '2026-10-11'),
(2, 'Juan Dela Cruz', '0918 234 5678', 'juan.delacruz@example.com', '2026-10-26'),
(3, 'Ana Reyes', '0919 345 6789', 'ana.reyes@example.com', '2026-11-10'),
(4, 'Carlo Mendoza', '0920 456 7890', 'carlo.mendoza@example.com', '2026-11-20'),
(5, 'Isabel Villanueva', '0921 567 8901', 'isabel.v@example.com', '2026-11-30');

-- --------------------------------------------------------

--
-- Table structure for table `store_orders`
--

CREATE TABLE `store_orders` (
  `id` int(11) NOT NULL,
  `order_number` varchar(30) NOT NULL,
  `customer_name` varchar(120) NOT NULL,
  `contact_number` varchar(30) NOT NULL,
  `delivery_address` varchar(255) NOT NULL,
  `order_date` datetime NOT NULL,
  `subtotal` decimal(10,2) NOT NULL,
  `delivery_fee` decimal(10,2) NOT NULL DEFAULT 0.00,
  `total_amount` decimal(10,2) NOT NULL,
  `payment_method` varchar(40) NOT NULL,
  `payment_status` varchar(20) NOT NULL DEFAULT 'Unpaid',
  `order_status` varchar(20) NOT NULL DEFAULT 'Pending'
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;

-- --------------------------------------------------------

--
-- Table structure for table `store_order_items`
--

CREATE TABLE `store_order_items` (
  `id` int(11) NOT NULL,
  `order_id` int(11) NOT NULL,
  `product_id` int(11) NOT NULL,
  `product_name` varchar(100) NOT NULL,
  `quantity` int(11) NOT NULL,
  `unit_price` decimal(10,2) NOT NULL,
  `line_total` decimal(10,2) NOT NULL
) ;

-- --------------------------------------------------------

--
-- Table structure for table `store_products`
--

CREATE TABLE `store_products` (
  `id` int(11) NOT NULL,
  `product_name` varchar(100) NOT NULL,
  `description` varchar(500) NOT NULL DEFAULT '',
  `category` varchar(50) NOT NULL,
  `price` decimal(10,2) NOT NULL,
  `stock_quantity` int(11) NOT NULL DEFAULT 0,
  `image_file` varchar(100) NOT NULL DEFAULT '',
  `is_active` tinyint(1) NOT NULL DEFAULT 1
) ;

--
-- Dumping data for table `store_products`
--

INSERT INTO `store_products` (`id`, `product_name`, `description`, `category`, `price`, `stock_quantity`, `image_file`, `is_active`) VALUES
(1, 'Spiral Notebook A5', 'A5 spiral notebook with 80 sheets of smooth ruled paper and a sturdy cover. Perfect for lectures.', 'School Supplies', 45.00, 60, 'notebook_a5.png', 1),
(2, 'Gel Pen Set (10 pcs)', 'Ten smooth-writing gel pens in assorted colors. Quick-drying ink that will not smudge your notes.', 'School Supplies', 89.00, 80, 'gel_pen_set.png', 1),
(3, 'Document Folder (5-pack)', 'Five durable plastic folders in bright colors to keep handouts and requirements organized.', 'School Supplies', 65.00, 45, 'document_folders.png', 1),
(4, 'Pastel Highlighter Set', 'Six pastel highlighters with chisel tips for marking key points without bleeding through the page.', 'School Supplies', 120.00, 50, 'highlighter_set.png', 1),
(5, 'Bond Paper A4 (100 sheets)', '100 sheets of 70gsm A4 bond paper for printing reports, activities and assignments.', 'School Supplies', 95.00, 70, 'bond_paper_a4.png', 1),
(6, 'USB Flash Drive 32GB', 'Compact 32GB USB flash drive with a lanyard hole. Carry your projects and files anywhere.', 'Electronics', 249.00, 40, 'usb_flash_drive.png', 1),
(7, 'Wired Headphones', 'Comfortable over-ear wired headphones with clear sound for online classes and study playlists.', 'Electronics', 399.00, 25, 'headphones.png', 1),
(8, 'Wireless Mouse', 'Quiet 2.4GHz wireless mouse with a smooth scroll wheel and long battery life.', 'Electronics', 329.00, 30, 'wireless_mouse.png', 1),
(9, 'Compact Keyboard', 'Slim compact keyboard with quiet keys that fits easily in any bag or desk.', 'Electronics', 599.00, 15, 'compact_keyboard.png', 1),
(10, 'Laptop Sleeve 14\"', 'Padded sleeve for laptops up to 14 inches with a zipper pocket for your charger.', 'Accessories', 450.00, 20, 'laptop_sleeve.png', 1),
(11, 'Phone Stand', 'Adjustable phone stand for video lectures, video calls and hands-free reading.', 'Accessories', 149.00, 35, 'phone_stand.png', 1),
(12, 'USB-C Charging Cable 1m', 'Durable 1-meter braided USB-C cable for fast charging and data transfer.', 'Accessories', 129.00, 50, 'charging_cable.png', 1),
(13, 'Student Backpack', 'Roomy water-resistant backpack with a padded laptop compartment and comfortable shoulder straps.', 'Accessories', 899.00, 12, 'student_backpack.png', 1),
(14, 'Desk Organizer', 'Three-cup desk organizer that keeps pens, scissors and highlighters within reach.', 'Study Essentials', 260.00, 18, 'desk_organizer.png', 1),
(15, 'Weekly Planner', 'Undated weekly planner with a monthly overview and a bookmark ribbon. Stay on top of every deadline.', 'Study Essentials', 175.00, 40, 'weekly_planner.png', 1),
(16, 'Sticky Notes Pack', 'Four-color sticky notes pack for reminders, quick ideas and marking textbook pages.', 'Study Essentials', 55.00, 90, 'sticky_notes.png', 1);

-- --------------------------------------------------------

--
-- Table structure for table `students`
--

CREATE TABLE `students` (
  `id` int(11) NOT NULL,
  `first_name` varchar(100) NOT NULL,
  `last_name` varchar(100) NOT NULL,
  `age` int(11) NOT NULL,
  `email` varchar(150) NOT NULL,
  `course` varchar(100) NOT NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;

--
-- Dumping data for table `students`
--

INSERT INTO `students` (`id`, `first_name`, `last_name`, `age`, `email`, `course`) VALUES
(1, 'Maria', 'Santos', 19, 'maria.santos@example.com', 'BSIT'),
(2, 'Juan', 'Dela Cruz', 20, 'juan.delacruz@example.com', 'BSCS'),
(3, 'Ana', 'Reyes', 18, 'ana.reyes@example.com', 'BSIT');

--
-- Indexes for dumped tables
--

--
-- Indexes for table `library_books`
--
ALTER TABLE `library_books`
  ADD PRIMARY KEY (`id`),
  ADD UNIQUE KEY `uq_library_books_isbn` (`isbn`),
  ADD KEY `idx_library_books_title` (`title`);

--
-- Indexes for table `library_borrow_transactions`
--
ALTER TABLE `library_borrow_transactions`
  ADD PRIMARY KEY (`id`),
  ADD KEY `idx_library_tx_member` (`member_id`),
  ADD KEY `idx_library_tx_book` (`book_id`),
  ADD KEY `idx_library_tx_status_due` (`status`,`due_date`);

--
-- Indexes for table `library_members`
--
ALTER TABLE `library_members`
  ADD PRIMARY KEY (`id`),
  ADD UNIQUE KEY `uq_library_members_email` (`email`),
  ADD KEY `idx_library_members_name` (`full_name`);

--
-- Indexes for table `store_orders`
--
ALTER TABLE `store_orders`
  ADD PRIMARY KEY (`id`),
  ADD UNIQUE KEY `uq_store_order_number` (`order_number`),
  ADD KEY `idx_store_orders_date` (`order_date`);

--
-- Indexes for table `store_order_items`
--
ALTER TABLE `store_order_items`
  ADD PRIMARY KEY (`id`),
  ADD KEY `idx_store_items_order` (`order_id`),
  ADD KEY `fk_store_items_product` (`product_id`);

--
-- Indexes for table `store_products`
--
ALTER TABLE `store_products`
  ADD PRIMARY KEY (`id`),
  ADD UNIQUE KEY `uq_store_product_name` (`product_name`),
  ADD KEY `idx_store_products_category` (`category`);

--
-- Indexes for table `students`
--
ALTER TABLE `students`
  ADD PRIMARY KEY (`id`);

--
-- AUTO_INCREMENT for dumped tables
--

--
-- AUTO_INCREMENT for table `library_books`
--
ALTER TABLE `library_books`
  MODIFY `id` int(11) NOT NULL AUTO_INCREMENT;

--
-- AUTO_INCREMENT for table `library_borrow_transactions`
--
ALTER TABLE `library_borrow_transactions`
  MODIFY `id` int(11) NOT NULL AUTO_INCREMENT;

--
-- AUTO_INCREMENT for table `library_members`
--
ALTER TABLE `library_members`
  MODIFY `id` int(11) NOT NULL AUTO_INCREMENT, AUTO_INCREMENT=6;

--
-- AUTO_INCREMENT for table `store_orders`
--
ALTER TABLE `store_orders`
  MODIFY `id` int(11) NOT NULL AUTO_INCREMENT;

--
-- AUTO_INCREMENT for table `store_order_items`
--
ALTER TABLE `store_order_items`
  MODIFY `id` int(11) NOT NULL AUTO_INCREMENT;

--
-- AUTO_INCREMENT for table `store_products`
--
ALTER TABLE `store_products`
  MODIFY `id` int(11) NOT NULL AUTO_INCREMENT;

--
-- AUTO_INCREMENT for table `students`
--
ALTER TABLE `students`
  MODIFY `id` int(11) NOT NULL AUTO_INCREMENT, AUTO_INCREMENT=4;

--
-- Constraints for dumped tables
--

--
-- Constraints for table `library_borrow_transactions`
--
ALTER TABLE `library_borrow_transactions`
  ADD CONSTRAINT `fk_library_tx_book` FOREIGN KEY (`book_id`) REFERENCES `library_books` (`id`) ON UPDATE CASCADE,
  ADD CONSTRAINT `fk_library_tx_member` FOREIGN KEY (`member_id`) REFERENCES `library_members` (`id`) ON UPDATE CASCADE;

--
-- Constraints for table `store_order_items`
--
ALTER TABLE `store_order_items`
  ADD CONSTRAINT `fk_store_items_order` FOREIGN KEY (`order_id`) REFERENCES `store_orders` (`id`),
  ADD CONSTRAINT `fk_store_items_product` FOREIGN KEY (`product_id`) REFERENCES `store_products` (`id`);
COMMIT;

/*!40101 SET CHARACTER_SET_CLIENT=@OLD_CHARACTER_SET_CLIENT */;
/*!40101 SET CHARACTER_SET_RESULTS=@OLD_CHARACTER_SET_RESULTS */;
/*!40101 SET COLLATION_CONNECTION=@OLD_COLLATION_CONNECTION */;
