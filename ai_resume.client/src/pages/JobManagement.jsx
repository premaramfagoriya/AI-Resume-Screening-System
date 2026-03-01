import { useEffect, useState } from "react";
import { api } from "../services/api";

export default function JobManagement() {

    const [jobs, setJobs] = useState([]);
    const [loading, setLoading] = useState(false);

    const [isEditing, setIsEditing] = useState(false);
    const [editingId, setEditingId] = useState(null);

    const [form, setForm] = useState({
        title: "",
        description: "",
        requiredSkills: "",
        experienceRequired: ""
    });



    // ============================================
    // Load Jobs
    // ============================================
    useEffect(() => {
        loadJobs();
    }, []);

    const loadJobs = async () => {

        try {

            setLoading(true);

            const res =
                await api.get("job/all");

            const normalized =
                res.data.map(job => ({
                    id: job.Id ?? job.id,
                    title: job.Title ?? job.title,
                    description: job.Description ?? job.description,
                    requiredSkills:
                        job.RequiredSkills ??
                        job.requiredSkills,
                    experienceRequired:
                        job.ExperienceRequired ??
                        job.experienceRequired
                }));

            setJobs(normalized);

        }
        catch {

            alert("Failed to load jobs");

        }
        finally {

            setLoading(false);

        }

    };



    // ============================================
    // Handle Input Change
    // ============================================
    const handleChange = (e) => {

        setForm({
            ...form,
            [e.target.name]: e.target.value
        });

    };



    // ============================================
    // Create Job
    // ============================================
    const createJob = async () => {

        if (!form.title || !form.requiredSkills) {

            alert("Title and Skills required");
            return;

        }

        try {

            await api.post("job/create", form);

            alert("Job created successfully");

            resetForm();
            loadJobs();

        }
        catch {

            alert("Create failed");

        }

    };



    // ============================================
    // Edit Job (Load into form)
    // ============================================
    const editJob = (job) => {

        setForm({
            title: job.title,
            description: job.description,
            requiredSkills: job.requiredSkills,
            experienceRequired: job.experienceRequired
        });

        setEditingId(job.id);
        setIsEditing(true);

    };



    // ============================================
    // Update Job
    // ============================================
    const updateJob = async () => {

        try {

            await api.put(`job/update/${editingId}`, form);

            alert("Job updated successfully");

            resetForm();
            loadJobs();

        }
        catch {

            alert("Update failed");

        }

    };



    // ============================================
    // Delete Job
    // ============================================
    const deleteJob = async (id) => {

        if (!window.confirm("Delete this job?"))
            return;

        try {

            await api.delete(`job/delete/${id}`);

            loadJobs();

        }
        catch {

            alert("Delete failed");

        }

    };



    // ============================================
    // Reset Form
    // ============================================
    const resetForm = () => {

        setForm({
            title: "",
            description: "",
            requiredSkills: "",
            experienceRequired: ""
        });

        setIsEditing(false);
        setEditingId(null);

    };



    // ============================================
    // UI
    // ============================================
    return (

        <div className="container mt-4">

            <h3 className="mb-4">
                Job Management
            </h3>



            {/* ================================= */}
            {/* Create / Edit Job Form */}
            {/* ================================= */}
            <div className="card shadow-sm mb-4">

                <div className="card-header fw-semibold">

                    {isEditing
                        ? "Edit Job"
                        : "Create New Job"}

                </div>

                <div className="card-body">

                    <input
                        className="form-control mb-2"
                        name="title"
                        placeholder="Job Title"
                        value={form.title}
                        onChange={handleChange}
                    />

                    <textarea
                        className="form-control mb-2"
                        name="description"
                        placeholder="Job Description"
                        rows="3"
                        value={form.description}
                        onChange={handleChange}
                    />

                    <input
                        className="form-control mb-2"
                        name="requiredSkills"
                        placeholder="Required Skills"
                        value={form.requiredSkills}
                        onChange={handleChange}
                    />

                    <input
                        className="form-control mb-3"
                        name="experienceRequired"
                        placeholder="Experience Required"
                        value={form.experienceRequired}
                        onChange={handleChange}
                    />



                    {!isEditing ? (

                        <button
                            className="btn btn-primary"
                            onClick={createJob}
                        >
                            Create Job
                        </button>

                    ) : (

                        <div className="d-flex gap-2">

                            <button
                                className="btn btn-success"
                                onClick={updateJob}
                            >
                                Update Job
                            </button>

                            <button
                                className="btn btn-secondary"
                                onClick={resetForm}
                            >
                                Cancel
                            </button>

                        </div>

                    )}

                </div>

            </div>



            {/* ================================= */}
            {/* Jobs Table */}
            {/* ================================= */}
            <div className="card shadow-sm">

                <div className="card-header fw-semibold">
                    All Jobs
                </div>

                <div className="card-body">

                    {loading ? (

                        <div>Loading jobs...</div>

                    ) : (

                        <table className="table table-striped">

                            <thead>

                                <tr>
                                    <th>Title</th>
                                    <th>Description</th>
                                    <th>Skills</th>
                                    <th>Experience</th>
                                    <th width="150">Action</th>
                                </tr>

                            </thead>

                            <tbody>

                                {jobs.map(job => (

                                    <tr key={job.id}>

                                        <td>{job.title}</td>

                                        <td>{job.description}</td>

                                        <td>{job.requiredSkills}</td>

                                        <td>{job.experienceRequired}</td>

                                        <td>

                                            <div className="d-flex gap-2">

                                                <button
                                                    className="btn btn-warning btn-sm"
                                                    onClick={() =>
                                                        editJob(job)
                                                    }
                                                >
                                                    Edit
                                                </button>

                                                <button
                                                    className="btn btn-danger btn-sm"
                                                    onClick={() =>
                                                        deleteJob(job.id)
                                                    }
                                                >
                                                    Delete
                                                </button>

                                            </div>

                                        </td>

                                    </tr>

                                ))}

                            </tbody>

                        </table>

                    )}

                </div>

            </div>

        </div>

    );

}