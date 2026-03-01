import { Routes, Route, NavLink, useNavigate } from "react-router-dom";
import { useState, useEffect } from "react";

import UploadResume from "./pages/UploadResume";
import HRDashboard from "./pages/HRDashboard";
import HRCharts from "./pages/HRCharts";
import JobManagement from "./pages/JobManagement";
import CandidateProfile from "./pages/CandidateProfile";
import Login from "./pages/Login";
import PrivateRoute from "./components/PrivateRoute";

import { getUserFromToken } from "./utils/auth";

// ----------------------------------------------------------------------
// Custom hook for authentication state and actions
// ----------------------------------------------------------------------
function useAuth() {
    const [user, setUser] = useState(null);
    const [loading, setLoading] = useState(true);

    useEffect(() => {
        const token = localStorage.getItem("token");
        if (token) {
            try {
                const userData = getUserFromToken();
                // Optional: check token expiration if your token includes an 'exp' claim
                if (userData?.exp && Date.now() >= userData.exp * 1000) {
                    localStorage.removeItem("token");
                    setUser(null);
                } else {
                    setUser(userData);
                }
            } catch {
                localStorage.removeItem("token");
                setUser(null);
            }
        }
        setLoading(false);
    }, []);

    const login = (token) => {
        localStorage.setItem("token", token);
        setUser(getUserFromToken());
    };

    const logout = () => {
        localStorage.removeItem("token");
        setUser(null);
    };

    return { user, loading, login, logout };
}

// ----------------------------------------------------------------------
// Navbar Component (can be moved to its own file)
// ----------------------------------------------------------------------
function Navbar({ user, onLogout }) {
    const navigate = useNavigate();
    const [isNavCollapsed, setIsNavCollapsed] = useState(true);

    const handleLogout = () => {
        onLogout();
        navigate("/login");
    };

    return (
        <nav className="navbar navbar-expand-lg navbar-dark bg-dark shadow-sm">
            <div className="container">
                <NavLink to="/" className="navbar-brand fw-bold">
                    AI Resume ATS
                </NavLink>

                <button
                    className="navbar-toggler"
                    type="button"
                    onClick={() => setIsNavCollapsed(!isNavCollapsed)}
                    aria-controls="navbarContent"
                    aria-expanded={!isNavCollapsed}
                    aria-label="Toggle navigation"
                >
                    <span className="navbar-toggler-icon"></span>
                </button>

                <div
                    className={`${isNavCollapsed ? "collapse" : ""} navbar-collapse`}
                    id="navbarContent"
                >
                    <ul className="navbar-nav ms-auto align-items-center">
                        <li className="nav-item">
                            <NavLink to="/" end className="nav-link">
                                Upload Resume
                            </NavLink>
                        </li>

                        {user ? (
                            <>
                                <li className="nav-item">
                                    <NavLink to="/hr" className="nav-link">
                                        HR Dashboard
                                    </NavLink>
                                </li>
                                <li className="nav-item">
                                    <NavLink to="/hr-charts" className="nav-link">
                                        Analytics
                                    </NavLink>
                                </li>
                                <li className="nav-item">
                                    <NavLink to="/jobs" className="nav-link">
                                        Job Management
                                    </NavLink>
                                </li>

                                <li className="nav-item ms-lg-3 text-white small">
                                    👤 {user?.unique_name || user?.name || user?.email}
                                </li>
                                <li className="nav-item ms-lg-3">
                                    <button
                                        className="btn btn-outline-light btn-sm"
                                        onClick={handleLogout}
                                    >
                                        Logout
                                    </button>
                                </li>
                            </>
                        ) : (
                            <li className="nav-item">
                                <NavLink to="/login" className="nav-link">
                                    HR Login
                                </NavLink>
                            </li>
                        )}
                    </ul>
                </div>
            </div>
        </nav>
    );
}

// ----------------------------------------------------------------------
// Main App Component
// ----------------------------------------------------------------------
export default function App() {
    const { user, loading, login, logout } = useAuth();

    if (loading) {
        return (
            <div className="d-flex justify-content-center align-items-center min-vh-100">
                <div className="spinner-border text-primary" role="status">
                    <span className="visually-hidden">Loading...</span>
                </div>
            </div>
        );
    }

    return (
        <div className="d-flex flex-column min-vh-100 bg-light">
            <Navbar user={user} onLogout={logout} />

            <main className="container py-4 flex-grow-1">
                <Routes>
                    <Route path="/" element={<UploadResume />} />
                    {/* Pass the login function to the Login component */}
                    <Route path="/login" element={<Login onLogin={login} />} />

                    <Route
                        path="/hr"
                        element={
                            <PrivateRoute>
                                <HRDashboard />
                            </PrivateRoute>
                        }
                    />
                    <Route
                        path="/hr-charts"
                        element={
                            <PrivateRoute>
                                <HRCharts />
                            </PrivateRoute>
                        }
                    />
                    <Route
                        path="/jobs"
                        element={
                            <PrivateRoute>
                                <JobManagement />
                            </PrivateRoute>
                        }
                    />
                    <Route
                        path="/candidate/:id"
                        element={
                            <PrivateRoute>
                                <CandidateProfile />
                            </PrivateRoute>
                        }
                    />

                    <Route
                        path="*"
                        element={
                            <div className="text-center mt-5">
                                <h3>Page Not Found</h3>
                                <p className="text-muted">The requested page does not exist.</p>
                            </div>
                        }
                    />
                </Routes>
            </main>

            <footer className="bg-white border-top mt-auto">
                <div className="container py-3 text-center">
                    <small className="text-muted">
                        © {new Date().getFullYear()} AI Resume ATS System
                        <br />
                        Built with React, ASP.NET Core, SQL Server & AI
                    </small>
                </div>
            </footer>
        </div>
    );
}