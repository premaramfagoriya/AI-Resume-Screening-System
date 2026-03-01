import { useState } from "react";
import { api } from "../services/api";

export default function UploadResume() {

    const [file, setFile] = useState(null);
    const [name, setName] = useState("");
    const [email, setEmail] = useState("");

    const [loading, setLoading] = useState(false);
    const [result, setResult] = useState(null);

    // ============================================
    // Handle Upload (Combined Smart + Old Logic)
    // ============================================
    const handleSubmit = async (e) => {

        e.preventDefault();

        if (!name.trim() || !email.trim()) {
            alert("Please enter name and email");
            return;
        }

        if (!file) {
            alert("Please select resume file");
            return;
        }

        try {

            setLoading(true);
            setResult(null);

            const formData = new FormData();
            formData.append("file", file);
            formData.append("name", name);
            formData.append("email", email);

            const res =
                await api.post(
                    "smart-resume/upload",   // ✅ NEW SMART API
                    formData
                );

            setResult(res.data);

        }
        catch (error) {

            console.error(
                error.response?.data ||
                error.message
            );

            alert("Upload & Analysis failed");

        }
        finally {
            setLoading(false);
        }
    };

    const getScoreColor = (score) => {
        if (score >= 75) return "bg-success";
        if (score >= 50) return "bg-warning";
        return "bg-danger";
    };

    return (

        <div className="container mt-5">

            <div className="row justify-content-center">

                <div className="col-lg-8">

                    <div className="card shadow-lg border-0">

                        <div className="card-header bg-dark text-white text-center">
                            <h4 className="mb-0">
                                AI Smart Resume Analyzer
                            </h4>
                        </div>

                        <div className="card-body">

                            {/* ================= FORM ================= */}
                            <form onSubmit={handleSubmit}>

                                <div className="row">

                                    <div className="col-md-6 mb-3">
                                        <label className="form-label">
                                            Full Name
                                        </label>
                                        <input
                                            type="text"
                                            className="form-control"
                                            value={name}
                                            onChange={(e) =>
                                                setName(e.target.value)
                                            }
                                        />
                                    </div>

                                    <div className="col-md-6 mb-3">
                                        <label className="form-label">
                                            Email
                                        </label>
                                        <input
                                            type="email"
                                            className="form-control"
                                            value={email}
                                            onChange={(e) =>
                                                setEmail(e.target.value)
                                            }
                                        />
                                    </div>

                                </div>

                                <div className="mb-3">
                                    <label className="form-label">
                                        Upload Resume (PDF/DOCX)
                                    </label>
                                    <input
                                        type="file"
                                        className="form-control"
                                        accept=".pdf,.docx"
                                        onChange={(e) =>
                                            setFile(e.target.files[0])
                                        }
                                    />
                                </div>

                                <button
                                    type="submit"
                                    className="btn btn-primary w-100"
                                    disabled={loading}
                                >
                                    {loading
                                        ? "Uploading & Analyzing..."
                                        : "Analyze Resume"}
                                </button>

                            </form>

                            {/* ================= RESULTS ================= */}
                            {result && (

                                <div className="mt-4">

                                    <hr />

                                    {/* OLD ATS RESULT */}
                                    <div className="alert alert-success text-center">
                                        <strong>Best Job Match:</strong>{" "}
                                        {result.bestMatch}
                                        <br />
                                        <strong>Match Score:</strong>{" "}
                                        {result.matchScore}%
                                    </div>

                                    {/* SMART ROLE + AI SCORE */}
                                    <div className="card shadow-sm mb-4">
                                        <div className="card-body text-center">

                                            <h6 className="text-muted">
                                                AI Suggested Role
                                            </h6>

                                            <h3 className="text-primary mb-4">
                                                {result.suggestedRole}
                                            </h3>

                                            <h6 className="text-muted">
                                                AI ATS Score
                                            </h6>

                                            <div
                                                className="progress"
                                                style={{ height: "30px" }}
                                            >
                                                <div
                                                    className={`progress-bar ${getScoreColor(result.aiScore)}`}
                                                    style={{
                                                        width: `${result.aiScore}%`
                                                    }}
                                                >
                                                    {result.aiScore}%
                                                </div>
                                            </div>

                                        </div>
                                    </div>

                                    {/* FEEDBACK */}
                                    <div className="card mb-3">
                                        <div className="card-header bg-info text-white">
                                            AI Resume Feedback
                                        </div>
                                        <div className="card-body">
                                            <pre style={{ whiteSpace: "pre-wrap" }}>
                                                {result.feedback}
                                            </pre>
                                        </div>
                                    </div>

                                    {/* INTERVIEW QUESTIONS */}
                                    <div className="card">
                                        <div className="card-header bg-warning">
                                            AI Interview Questions
                                        </div>
                                        <div className="card-body">
                                            <pre style={{ whiteSpace: "pre-wrap" }}>
                                                {result.interviewQuestions}
                                            </pre>
                                        </div>
                                    </div>

                                </div>

                            )}

                        </div>

                    </div>

                </div>

            </div>

        </div>
    );
}