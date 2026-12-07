import axios from 'axios';

export default defineNuxtPlugin(() => {
    const config = useRuntimeConfig();
    const { user, initializeSession } = useAuth();
    const instance = axios.create({
        baseURL: config.public.apiBase,
        withCredentials: true
    });
    instance.interceptors.response.use(undefined, async error => {
        const request = error.config;
        if (error.response?.status !== 401 || !request || request._retry || request.url?.includes('/auth/'))
            return Promise.reject(error);

        request._retry = true;
        try {
            const refreshedUser = await initializeSession();
            if (!refreshedUser) throw error;
            return instance(request);
        } catch {
            user.value = null;
            return Promise.reject(error);
        }
    });

    return {
        provide: {
            axios: instance
        }
    };
});