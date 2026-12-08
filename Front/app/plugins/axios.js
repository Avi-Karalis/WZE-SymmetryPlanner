import axios from 'axios';

export default defineNuxtPlugin(() => {
    const config = useRuntimeConfig();
    const { user, offlineMode, initializeSession } = useAuth();
    const instance = axios.create({
        baseURL: config.public.apiBase,
        withCredentials: true
    });
    instance.interceptors.request.use(request => {
        if (offlineMode.value && !request.url?.includes('/auth/')) {
            const error = new Error('Protected API calls require an online session.')
            error.code = 'ERR_OFFLINE_SESSION'
            return Promise.reject(error)
        }
        return request
    })

    instance.interceptors.response.use(undefined, async error => {
        const request = error.config;
        if (offlineMode.value) return Promise.reject(error)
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