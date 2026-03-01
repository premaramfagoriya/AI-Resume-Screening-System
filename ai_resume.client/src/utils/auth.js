import { jwtDecode } from "jwt-decode";

export const getToken = () => {
    return localStorage.getItem("token");
};

export const getUserFromToken = () => {
    const token = getToken();
    if (!token) return null;

    try {
        const decoded = jwtDecode(token);
        return decoded;
    } catch {
        return null;
    }
};

export const getTokenExpiry = () => {
    const user = getUserFromToken();
    if (!user?.exp) return null;

    return user.exp * 1000; // convert to milliseconds
};