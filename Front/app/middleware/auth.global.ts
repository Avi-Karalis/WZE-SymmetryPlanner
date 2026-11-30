export default defineNuxtRouteMiddleware(async (to) => {
	if (!process.client) return;

	const { user, initializeSession } = useAuth();
	if (!user.value) await initializeSession();

	if (to.path === "/login") {
		if (user.value) return navigateTo("/force-lists");
		return;
	}

	if (!user.value) return navigateTo("/login");

	if (to.path.startsWith("/admin") && !["Admin", "SuperAdmin"].includes(user.value.role)) {
		return navigateTo("/force-lists");
	}
});
