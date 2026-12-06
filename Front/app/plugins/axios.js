import axios from 'axios';

export default defineNuxtPlugin(() => {
    const config = useRuntimeConfig();
    const user = useState('auth-user', () => null);
    const instance = axios.create({
        baseURL: config.public.apiBase,
        withCredentials: true
    });
    let refreshPromise = null;

    instance.interceptors.response.use(undefined, async error => {
        const request = error.config;
        if (error.response?.status !== 401 || !request || request._retry || request.url?.includes('/auth/'))
            return Promise.reject(error);

        request._retry = true;
        try {
            refreshPromise ??= instance.post('/auth/refresh').finally(() => {
                refreshPromise = null;
            });
            const { data } = await refreshPromise;
            user.value = data;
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