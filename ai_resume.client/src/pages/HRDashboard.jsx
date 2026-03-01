import { useEffect, useState } from "react";
import { api } from "../services/api";
import { Link } from "react-router-dom";

export default function HRDashboard() {

    const [jobs, setJobs] = useState([]);
    const [selectedJob, setSelectedJob] = useState("");

    const [ranking, setRanking] = useState([]);

    const [loadingJobs, setLoadingJobs] = useState(false);
    const [loadingRanking, setLoadingRanking] = useState(false);

    const [search, setSearch] = useState("");
    const [statusFilter, setStatusFilter] = useState("");
    const [minScore, setMinScore] = useState("");


    // ==================================================
    // Load Jobs
    // ==================================================
    const loadJobs = async () => {

        try {

            setLoadingJobs(true);

            const res = await api.get("job/all");

            const normalized =
                (res.data || [])
                    .map(job => {

                        const id =
                            Number(job.Id ?? job.id);

                        if (!id) return null;

                        return {
                            id,
                            title:
                                job.Title ??
                                job.title ??
                                "Untitled Job"
                        };

                    })
                    .filter(Boolean);

            setJobs(normalized);

        }
        catch {

            alert("Failed to load jobs");

        }
        finally {

            setLoadingJobs(false);

        }
    };


    // ==================================================
    // Load Ranking with filters
    // ==================================================
    const loadRanking = async (jobIdValue = selectedJob) => {

        const jobId = Number(jobIdValue);

        setSelectedJob(jobId);

        if (!jobId) {

            setRanking([]);

            return;
        }

        try {

            setLoadingRanking(true);

            const res =
                await api.get(
                    `hr/ranking/${jobId}?search=${search}&status=${statusFilter}&minScore=${minScore || 0}`
                );


            const candidates =
                (res.data || [])
                    .map(r => {

                        const candidateId =
                            Number(
                                r.CandidateId ??
                                r.candidateId
                            );

                        if (!candidateId)
                            return null;

                        return {

                            candidateId,

                            name:
                                r.Name ??
                                r.name ??
                                "Unknown",

                            email:
                                r.Email ??
                                r.email ??
                                "Unknown",

                            atsScore:
                                Number(
                                    r.MatchPercentage ??
                                    r.matchPercentage ??
                                    0
                                ),

                            status:
                                r.Status ??
                                "Pending",

                            aiScore: null
                        };

                    })
                    .filter(Boolean);


            // ==================================================
            // Load AI scores
            // ==================================================
            const updated =
                await Promise.all(

                    candidates.map(async c => {

                        try {

                            const formData =
                                new FormData();

                            formData.append(
                                "candidateId",
                                c.candidateId
                            );

                            formData.append(
                                "jobId",
                                jobId
                            );

                            const aiRes =
                                await api.post(
                                    "resume/openrouter-score",
                                    formData
                                );

                            return {

                                ...c,

                                aiScore:
                                    Number(
                                        aiRes.data?.aiScore ??
                                        0
                                    )
                            };

                        }
                        catch {

                            return {
                                ...c,
                                aiScore: "N/A"
                            };

                        }

                    })

                );


            // sort by ATS score
            updated.sort(
                (a, b) =>
                    b.atsScore - a.atsScore
            );

            setRanking(updated);

        }
        catch {

            alert("Failed to load candidates");

        }
        finally {

            setLoadingRanking(false);

        }
    };


    // ==================================================
    // Update candidate status
    // ==================================================
    const updateStatus = async (
        candidateId,
        status
    ) => {

        try {

            await api.put(
                `hr/status?candidateId=${candidateId}&jobId=${selectedJob}&status=${status}`
            );

            loadRanking();

        }
        catch {

            alert("Failed to update status");

        }
    };


    // ==================================================
    // Load jobs on mount
    // ==================================================
    useEffect(() => {

        loadJobs();

    }, []);


    // ==================================================
    // UI
    // ==================================================
    return (

        <div className="container mt-4">

            <h3 className="mb-4">
                HR Dashboard — AI Resume Screening
            </h3>


            {/* Job selector */}
            <select
                className="form-select mb-3"
                value={selectedJob}
                onChange={e =>
                    loadRanking(e.target.value)
                }
            >

                <option value="">
                    Select Job
                </option>

                {jobs.map(job => (

                    <option
                        key={job.id}
                        value={job.id}
                    >
                        {job.title}
                    </option>

                ))}

            </select>



            {/* Filters */}
            <div className="row mb-3">

                <div className="col">

                    <input
                        className="form-control"
                        placeholder="Search candidate"
                        value={search}
                        onChange={e =>
                            setSearch(e.target.value)
                        }
                    />

                </div>

                <div className="col">

                    <select
                        className="form-select"
                        value={statusFilter}
                        onChange={e =>
                            setStatusFilter(e.target.value)
                        }
                    >

                        <option value="">
                            All Status
                        </option>

                        <option>
                            Pending
                        </option>

                        <option>
                            Shortlisted
                        </option>

                        <option>
                            Rejected
                        </option>

                        <option>
                            Hired
                        </option>

                    </select>

                </div>

                <div className="col">

                    <input
                        type="number"
                        className="form-control"
                        placeholder="Min Score"
                        value={minScore}
                        onChange={e =>
                            setMinScore(e.target.value)
                        }
                    />

                </div>

                <div className="col">

                    <button
                        className="btn btn-primary w-100"
                        onClick={() =>
                            loadRanking()
                        }
                    >
                        Apply Filter
                    </button>

                </div>

            </div>



            {/* Loading */}
            {loadingRanking &&
                <div className="alert alert-info">
                    Loading candidates...
                </div>
            }



            {/* Table */}
            {!loadingRanking &&
                ranking.length > 0 && (

                    <div className="card shadow">

                        <div className="card-body">

                            <table className="table table-striped">

                                <thead className="table-dark">

                                    <tr>

                                        <th>Rank</th>
                                        <th>Name</th>
                                        <th>Email</th>
                                        <th>ATS</th>
                                        <th>AI</th>
                                        <th>Status</th>
                                        <th>Actions</th>

                                    </tr>

                                </thead>

                                <tbody>

                                    {ranking.map(
                                        (c, index) => (

                                            <tr key={c.candidateId}>

                                                <td>
                                                    {index + 1}
                                                </td>

                                                <td>
                                                    <Link
                                                        to={`/candidate/${c.candidateId}`}
                                                    >
                                                        {c.name}
                                                    </Link>
                                                </td>

                                                <td>
                                                    {c.email}
                                                </td>

                                                <td>
                                                    <ScoreBadge score={c.atsScore} />
                                                </td>

                                                <td>
                                                    <ScoreBadge score={c.aiScore} />
                                                </td>

                                                <td>
                                                    <StatusBadge status={c.status} />
                                                </td>

                                                <td>

                                                    <button
                                                        className="btn btn-success btn-sm me-1"
                                                        onClick={() =>
                                                            updateStatus(
                                                                c.candidateId,
                                                                "Shortlisted"
                                                            )
                                                        }
                                                    >
                                                        Shortlist
                                                    </button>

                                                    <button
                                                        className="btn btn-danger btn-sm me-1"
                                                        onClick={() =>
                                                            updateStatus(
                                                                c.candidateId,
                                                                "Rejected"
                                                            )
                                                        }
                                                    >
                                                        Reject
                                                    </button>

                                                    <button
                                                        className="btn btn-primary btn-sm"
                                                        onClick={() =>
                                                            updateStatus(
                                                                c.candidateId,
                                                                "Hired"
                                                            )
                                                        }
                                                    >
                                                        Hire
                                                    </button>

                                                </td>

                                            </tr>

                                        ))}

                                </tbody>

                            </table>

                        </div>

                    </div>

                )}

        </div>

    );
}



// ==================================================
// Score Badge
// ==================================================
function ScoreBadge({ score }) {

    if (score === null || score === "N/A")
        return <span className="badge bg-secondary">N/A</span>;

    const value = Number(score);

    let color = "bg-danger";

    if (value >= 75)
        color = "bg-success";

    else if (value >= 50)
        color = "bg-warning text-dark";

    return (
        <span className={`badge ${color}`}>
            {value.toFixed(1)}%
        </span>
    );
}



// ==================================================
// Status Badge
// ==================================================
function StatusBadge({ status }) {

    const map = {

        Pending: "bg-secondary",

        Shortlisted: "bg-success",

        Rejected: "bg-danger",

        Hired: "bg-primary"
    };

    return (
        <span className={`badge ${map[status] || "bg-secondary"}`}>
            {status}
        </span>
    );
}