# FakeCoursera Project Documentation

## 📚 Project Overview
**FakeCoursera** is a robust online learning platform designed to mimic the core functionalities of major e-learning systems like Coursera. It serves as a comprehensive Course Management System (CMS) allowing users to enroll in courses, track their progress through modules and lessons, take quizzes, and earn certificates upon completion.

The application is built using a modern **ASP.NET Core MVC** architecture, ensuring scalability and maintainability. It leverages **PostgreSQL** for reliable data storage and **Firebase** for secure authentication.

---

## 📑 Table of Contents
- [Project Overview](#-project-overview)
- [✨ Key Features](#-key-features)
- [🛠️ Technology Stack](#️-technology-stack)
- [🏗️ Architecture](#️-architecture)
- [💾 Data Models](#-data-models)
- [🚀 Setup & Installation](#-setup--installation)

---

## ✨ Key Features
*   **User Authentication**: Secure login and registration utilizing **Firebase Authentication** (Google Sign-In integration supported) and Cookie-based session management.
*   **Course Management**: Hierarchical structure of Courses, Modules, and Lessons.
*   **Progress Tracking**: Granular tracking of user progress at the lesson, module, and course levels.
*   **Assessment System**: Integrated quizzes with questions and answers to test user knowledge.
*   **Certification**: Automatic generation of certificates upon successful course completion.
*   **Role-Based Access**: Distinction between standard `User` and `Admin` roles for content management.

---

## 🛠️ Technology Stack

### Backend
*   **Framework**: [ASP.NET Core MVC 6+](https://dotnet.microsoft.com/apps/aspnet/mvc)
*   **Language**: C#
*   **ORM**: [Entity Framework Core](https://docs.microsoft.com/en-us/ef/core/)

### Database
*   **System**: [PostgreSQL](https://www.postgresql.org/)
*   **Provider**: Npgsql
*   **Configuration**: Connection string managed via `appsettings.json`.

### Authentication & Security
*   **Service**: [Firebase Admin SDK](https://firebase.google.com/docs/admin/setup)
*   **Auth Type**: Cookie Authentication scheme.
*   **Authorization**: Role-based policies (User/Admin).

### Frontend
*   **Engine**: Razor Views (`.cshtml`)
*   **Styling**: Customized CSS and Bootstrap (implied by standard MVC templates).

---

## 🏗️ Architecture
The project follows the standard **Model-View-Controller (MVC)** architectural pattern:

1.  **Controllers**: Handle HTTP requests, process user input, interact with services, and return Views.
2.  **Views**: Render the user interface using Razor syntax to display data dynamically.
3.  **Models**: Define the shape of the data and business logic entities.

### Key Directories
*   `Controllers/`: Contains logic for routing and handling requests (e.g., `AccountController`, `CourseController`).
*   `Models/`: Entity definitions representing database tables.
*   `Data/`: Database context (`ApplicationDbContext`) configuration.
*   `Services/`: Business logic layer separating complex operations from controllers (e.g., `CourseService` for progress calculations, `CertificateService` for issuing credentials).

---

## 💾 Data Models
The database schema is designed to support a rich learning environment. Below are the key entities:

### 👤 Users & Roles
*   **User**: Represents a learner. Stores `FirebaseUid`, `Email`, and comprehensive navigation properties for their progress and enrollments.
*   **Admin**: Inherits from User, representing privileged accounts capable of managing content.

### 📚 Course Structure
*   **Course**: The top-level entity containing `Title`, `Description`, `Category`, `Level`, and a collection of `Modules`.
*   **Module**: A section within a course (e.g., "Week 1"), containing multiple `Lessons`.
*   **Lesson**: The actual content unit (video, text) users consume.

### 📝 Assessment
*   **Quiz**: linked to a Course or Module.
*   **Question**: Individual items within a quiz.
*   **Answer**: Possible choices for a question.
*   **QuizAttempt**: Records a user's attempt at a quiz, including their score.

### 📈 Progress Tracking
*   **LessonProgress**: Tracks if a specific lesson is completed by a user.
*   **ModuleProgress**: Aggregates lesson progress to track module completion.
*   **CourseProgress**: Aggregates module progress to track overall course completion.

### 🏆 Achievements
*   **Certificate**: Issued to a `User` for a specific `Course` upon 100% completion.

---

## 🚀 Setup & Installation

### Prerequisites
*   [.NET SDK 6.0 or later](https://dotnet.microsoft.com/download)
*   [PostgreSQL Server](https://www.postgresql.org/download/)
*   [Firebase Project](https://firebase.google.com/)

### Configuration steps
1.  **Clone the repository**:
    ```bash
    git clone https://github.com/yassine-AO/FakeCoursera.git
    cd FakeCoursera
    ```

2.  **Database Configuration**:
    Update `appsettings.json` with your PostgreSQL connection string:
    ```json
    "ConnectionStrings": {
      "DefaultConnection": "Host=localhost;Database=FakeCourseraDb;Username=postgres;Password=yourpassword"
    }
    ```

3.  **Firebase Credentials**:
    *   Obtain your `firebase-service-account.json` from the Firebase Console.
    *   Place it in the root directory of the project.

4.  **Apply Migrations**:
    Initialize the database schema:
    ```bash
    dotnet ef database update
    ```

5.  **Run the Application**:
    ```bash
    dotnet run
    ```
    The application will typically start at `https://localhost:5001` or `http://localhost:5000`.