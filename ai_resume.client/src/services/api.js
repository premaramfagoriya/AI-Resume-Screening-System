import axios from "axios";

export const api = axios.create({
    baseURL: "https://localhost:7254/api/"
});


// ===============================================
// Attach JWT Token Automatically
// ===============================================
api.interceptors.request.use(
    (config) => {

        const token = localStorage.getItem("token");

        if (token) {
            config.headers.Authorization = `Bearer ${token}`;
        }

        return config;
    },
    (error) => {
        return Promise.reject(error);
    }
);


// ===============================================
// Handle Unauthorized (Token Expired)
// ===============================================
api.interceptors.response.use(
    (response) => response,
    (error) => {

        if (error.response?.status === 401) {

            // Token expired or invalid
            localStorage.removeItem("token");

            window.location.href = "/login";
        }

        return Promise.reject(error);
    }
);