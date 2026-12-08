export default defineNuxtRouteMiddleware(async (to) => {
	if (!process.client) return;

	const { user, offlineMode, initializeSession } = useAuth();
	if (!user.value) await initializeSession();

	if (offlineMode.value && !to.path.startsWith("/force-lists")) {
		return navigateTo("/force-lists");
	}

	if (to.path === "/login") {
		if (user.value) return navigateTo("/force-lists");
		return;
	}

	if (!user.value) return navigateTo("/login");

	const role = (user.value as { role?: string } | null)?.role;
	if (to.path.startsWith("/admin") && !["Admin", "SuperAdmin"].includes(role ?? "")) {
		return navigateTo("/force-lists");
	}
});
