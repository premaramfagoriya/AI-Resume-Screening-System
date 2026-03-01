

# 🚀 AI Resume Screening & ATS Matching System

An intelligent full-stack web application that automates resume screening using ATS scoring and AI-powered skill analysis. The system helps HR efficiently shortlist candidates by matching resumes with job descriptions and ranking them based on relevance.

---

## 📌 Overview

Manual resume screening is time-consuming and inconsistent. This system solves that by:

* Parsing uploaded resumes (PDF/DOCX)
* Extracting skills using AI
* Comparing resumes with job role requirements
* Generating ATS compatibility scores
* Ranking candidates automatically

Built using a modern full-stack architecture with scalable backend services and an interactive HR dashboard.

---

## 🛠 Tech Stack

### 💻 Frontend

* React.js
* JavaScript (ES6+)
* Bootstrap
* Axios

### ⚙ Backend

* ASP.NET Core Web API
* Dapper ORM
* RESTful Architecture

### 🗄 Database

* SQL Server

### 🤖 AI Integration

* OpenRouter API / Gemini API
* Resume skill extraction
* AI-based content analysis
* Intelligent job-role matching

---

## 🔥 Key Features

* 📄 Resume Upload (PDF / DOCX support)
* 🧠 AI-Based Skill Extraction
* 📊 ATS Score Calculation
* 🏷 Job Role Matching
* 🥇 Automatic Candidate Ranking
* 👨‍💼 HR Dashboard for role selection
* 📂 Resume Parsing & Text Processing
* 🔐 Secure API Architecture

---

## 🏗 System Architecture

Frontend (React)
⬇
ASP.NET Core Web API
⬇
AI Services + ATS Logic
⬇
SQL Server Database

The backend handles:

* Resume parsing
* Skill comparison logic
* ATS scoring algorithm
* AI API integration
* Ranking generation

---

## 📁 Project Structure

```
AI-Resume-Screening-System/
│
├── Backend/
│   ├── Controllers/
│   ├── Services/
│   ├── Models/
│   ├── DbHelper.cs
│   └── Program.cs
│
├── Frontend/
│   ├── src/
│   ├── components/
│   └── package.json
│
└── README.md
```

---

## ⚙️ Installation & Setup

### 1️⃣ Clone Repository

```
git clone https://github.com/premaramfagoriya/AI-Resume-Screening-System.git
cd AI-Resume-Screening-System
```

---

### 2️⃣ Backend Setup

```
cd Backend
```

* Update `appsettings.json`

  * Add SQL Server connection string
  * Add AI API key (OpenRouter / Gemini)
  * Add jwt Authentication

Run the API:

```
dotnet run
```

Backend will start at:

```
https://localhost:xxxx
```

---

### 3️⃣ Frontend Setup

```
cd Frontend
npm install
npm run dev
```

Frontend will start at:

```
http://localhost:5173
```

---

## 📊 ATS Matching Logic (Core Highlight)

The system evaluates:

* Required skills match %
* Keyword relevance
* Experience alignment
* Skill frequency scoring
* AI-based semantic similarity

Final ATS Score is generated using weighted scoring logic.

---

## 🎯 Use Case

Ideal for:

* HR departments
* Recruitment agencies
* Campus hiring systems
* Automated candidate shortlisting platforms

---

## 🔒 Security Considerations

* API keys stored securely in configuration
* No sensitive credentials committed
* Proper separation of frontend and backend

---

## 📈 Future Enhancements

* JWT Authentication
* Admin Role Management
* Resume Feedback Generator
* Email Notification System
* Deployment on Azure / AWS
* Docker Containerization

---

## 👨‍💻 Developer

**Premaram Fagoriya**
Full Stack Developer (React + .NET Core)
B.Tech CSE

---

# ⭐ If you found this project useful, consider giving it a star!

---


