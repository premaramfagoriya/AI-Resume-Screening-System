import { useEffect, useState } from "react";
import { useParams } from "react-router-dom";
import { api } from "../services/api";

export default function CandidateProfile() {

    const { id } = useParams();

    const [candidate, setCandidate] = useState(null);
    const [jobs, setJobs] = useState([]);

    const [feedback, setFeedback] = useState("");
    const [loadingProfile, setLoadingProfile] = useState(true);
    const [loadingFeedback, setLoadingFeedback] = useState(true);

    const resumeUrl =
        `https://localhost:7254/api/candidate/resume/${id}`;



    // ============================================
    // Load Profile
    // ============================================
    useEffect(() => {

        loadProfile();
        loadFeedback();

    }, [id]);



    const loadProfile = async () => {

        try {

            setLoadingProfile(true);

            const res =
                await api.get(`candidate/${id}`);

            setCandidate(res.data.candidate);
            setJobs(res.data.appliedJobs || []);

        }
        catch {

            alert("Failed to load candidate profile");

        }
        finally {

            setLoadingProfile(false);

        }

    };



    // ============================================
    // Load AI Feedback
    // ============================================
    const loadFeedback = async () => {

        try {

            setLoadingFeedback(true);

            const res =
                await api.get(`candidate/feedback/${id}`);

            setFeedback(
                res.data.feedback ||
                "No feedback available"
            );

        }
        catch {

            setFeedback(
                "Unable to generate AI feedback"
            );

        }
        finally {

            setLoadingFeedback(false);

        }

    };



    // ============================================
    // Loading State
    // ============================================
    if (loadingProfile)
        return (
            <div className="container mt-5 text-center">
                <div className="spinner-border text-primary" />
                <p className="mt-2">Loading profile...</p>
            </div>
        );



    if (!candidate)
        return (
            <div className="container mt-5">
                <div className="alert alert-danger">
                    Candidate not found
                </div>
            </div>
        );



    // ============================================
    // UI
    // ============================================
    return (

        <div className="container mt-4">

            {/* ========================================= */}
            {/* Candidate Info */}
            {/* ========================================= */}
            <div className="card shadow-sm mb-4">

                <div className="card-body d-flex justify-content-between align-items-center">

                    <div>

                        <h4 className="mb-1">
                            {candidate.Name}
                        </h4>

                        <div className="text-muted">
                            {candidate.Email}
                        </div>

                    </div>


                    {/* View Resume Button */}
                    <button
                        className="btn btn-primary"
                        onClick={() =>
                            window.open(resumeUrl, "_blank")
                        }
                    >
                        View Resume
                    </button>

                </div>

            </div>



            {/* ========================================= */}
            {/* Resume Preview */}
            {/* ========================================= */}
            <div className="card shadow-sm mb-4">

                <div className="card-header fw-semibold">
                    Resume Preview
                </div>

                <div className="card-body p-0">

                    <iframe
                        src={resumeUrl}
                        title="Resume Preview"
                        width="100%"
                        height="600px"
                        style={{
                            border: "none",
                            borderRadius: "8px"
                        }}
                    />

                </div>

            </div>



            {/* ========================================= */}
            {/* ATS Scores */}
            {/* ========================================= */}
            <div className="card shadow-sm mb-4">

                <div className="card-header fw-semibold">
                    Applied Jobs & ATS Scores
                </div>

                <div className="card-body">

                    {jobs.length === 0 ? (

                        <div className="text-muted">
                            No job applications found.
                        </div>

                    ) : (

                        <table className="table table-striped align-middle">

                            <thead>

                                <tr>

                                    <th>Job Title</th>

                                    <th style={{ width: "150px" }}>
                                        ATS Score
                                    </th>

                                    <th>
                                        Missing Skills
                                    </th>

                                </tr>

                            </thead>

                            <tbody>

                                {jobs.map(job => (

                                    <tr key={job.JobId}>

                                        <td>
                                            {job.Title}
                                        </td>

                                        <td>

                                            <span
                                                className={`badge ${
                                                    job.MatchPercentage >= 75
                                                        ? "bg-success"
                                                        : job.MatchPercentage >= 50
                                                        ? "bg-warning text-dark"
                                                        : "bg-danger"
                                                }`}
                                            >
                                                {job.MatchPercentage}%
                                            </span>

                                        </td>

                                        <td>

                                            {job.MissingKeywords ||
                                                "None"}

                                        </td>

                                    </tr>

                                ))}

                            </tbody>

                        </table>

                    )}

                </div>

            </div>



            {/* ========================================= */}
            {/* AI Feedback */}
            {/* ========================================= */}
            <div className="card shadow-sm">

                <div className="card-header bg-primary text-white fw-semibold">

                    AI Resume Feedback

                </div>

                <div className="card-body">

                    {loadingFeedback ? (

                        <div className="text-center">

                            <div className="spinner-border text-primary" />

                            <div className="mt-2">
                                Generating AI feedback...
                            </div>

                        </div>

                    ) : (

                        <pre
                            style={{
                                whiteSpace: "pre-wrap",
                                fontFamily: "inherit",
                                margin: 0
                            }}
                        >
                            {feedback}
                        </pre>

                    )}

                </div>

            </div>

        </div>

    );

}