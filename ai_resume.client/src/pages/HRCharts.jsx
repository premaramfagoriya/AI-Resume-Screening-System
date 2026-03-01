import { useEffect, useState } from "react";
import { api } from "../services/api";

import {
    Chart as ChartJS,
    CategoryScale,
    LinearScale,
    BarElement,
    Title,
    Tooltip,
    Legend
} from "chart.js";

import { Bar } from "react-chartjs-2";

ChartJS.register(
    CategoryScale,
    LinearScale,
    BarElement,
    Title,
    Tooltip,
    Legend
);

export default function HRCharts() {

    const [jobs, setJobs] = useState([]);
    const [selectedJob, setSelectedJob] = useState("");
    const [ranking, setRanking] = useState([]);

    const [loadingJobs, setLoadingJobs] = useState(false);
    const [loadingChart, setLoadingChart] = useState(false);
    const [error, setError] = useState("");



    // ============================================
    // Load Jobs on Component Mount
    // ============================================
    useEffect(() => {
        loadJobs();
    }, []);



    // ============================================
    // Load Jobs
    // ============================================
    const loadJobs = async () => {

        try {

            setLoadingJobs(true);
            setError("");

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
        catch (err) {

            console.error(err);

            setError("Failed to load jobs");

        }
        finally {

            setLoadingJobs(false);

        }
    };



    // ============================================
    // Load Ranking
    // ============================================
    const loadRanking = async (jobIdValue) => {

        const jobId = Number(jobIdValue);

        setSelectedJob(jobId);

        if (!jobId) {
            setRanking([]);
            return;
        }

        try {

            setLoadingChart(true);
            setError("");

            const res =
                await api.get(`hr/ranking/${jobId}`);

            const normalized =
                (res.data || [])
                    .map(r => {

                        const score =
                            Number(
                                r.MatchPercentage ??
                                r.matchPercentage ??
                                0
                            );

                        return {

                            name:
                                r.Name ??
                                r.name ??
                                "Unknown",

                            score
                        };

                    });

            setRanking(normalized);

        }
        catch (err) {

            console.error(err);

            setError("Failed to load ranking");

        }
        finally {

            setLoadingChart(false);

        }
    };



    // ============================================
    // Chart Data
    // ============================================
    const chartData = {

        labels: ranking.map(r => r.name),

        datasets: [
            {
                label: "ATS Score (%)",

                data: ranking.map(r => r.score),

                borderRadius: 6,

                backgroundColor:
                    "rgba(54, 162, 235, 0.7)"
            }
        ]
    };



    // ============================================
    // Chart Options
    // ============================================
    const chartOptions = {

        responsive: true,

        maintainAspectRatio: false,

        plugins: {

            legend: {
                position: "top"
            },

            title: {
                display: true,
                text: "Candidate ATS Score Comparison",
                font: {
                    size: 18
                }
            }
        },

        scales: {

            y: {

                beginAtZero: true,

                max: 100,

                title: {
                    display: true,
                    text: "Score (%)"
                }

            }

        }

    };



    // ============================================
    // Stats
    // ============================================
    const avgScore =
        ranking.length > 0
            ? (
                ranking.reduce(
                    (sum, r) => sum + r.score, 0
                ) / ranking.length
            ).toFixed(1)
            : 0;



    // ============================================
    // UI
    // ============================================
    return (

        <div className="container mt-5">

            {/* Header */}
            <div className="mb-4">

                <h2 className="fw-bold">
                    HR Analytics Dashboard
                </h2>

                <p className="text-muted">
                    Analyze candidate ATS performance and ranking
                </p>

            </div>



            {/* Job Selector */}
            <div className="card p-3 mb-4 shadow-sm">

                <label className="form-label fw-semibold">

                    Select Job Position

                </label>

                <select
                    className="form-select"
                    value={selectedJob}
                    onChange={(e) =>
                        loadRanking(e.target.value)
                    }
                    disabled={loadingJobs}
                >

                    <option value="">
                        -- Select Job --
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

            </div>



            {/* Error */}
            {error && (

                <div className="alert alert-danger">

                    {error}

                </div>

            )}



            {/* Stats */}
            {ranking.length > 0 && (

                <div className="row mb-4">

                    <div className="col-md-4">

                        <div className="card p-3 shadow-sm">

                            <h6 className="text-muted">
                                Total Candidates
                            </h6>

                            <h4>
                                {ranking.length}
                            </h4>

                        </div>

                    </div>

                    <div className="col-md-4">

                        <div className="card p-3 shadow-sm">

                            <h6 className="text-muted">
                                Average Score
                            </h6>

                            <h4>
                                {avgScore}%
                            </h4>

                        </div>

                    </div>

                </div>

            )}



            {/* Loading */}
            {loadingChart && (

                <div className="alert alert-info">

                    Loading analytics...

                </div>

            )}



            {/* Chart */}
            {!loadingChart &&
                ranking.length > 0 && (

                    <div className="card shadow-sm p-4">

                        <div style={{ height: "400px" }}>

                            <Bar
                                data={chartData}
                                options={chartOptions}
                            />

                        </div>

                    </div>

                )}



            {/* Empty state */}
            {!loadingChart &&
                selectedJob &&
                ranking.length === 0 && (

                    <div className="alert alert-warning">

                        No candidate data available for this job.

                    </div>

                )}

        </div>

    );
}