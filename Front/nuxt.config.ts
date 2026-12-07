// https://nuxt.com/docs/api/configuration/nuxt-config
export default defineNuxtConfig({
	compatibilityDate: "2025-07-15",
	devtools: { enabled: true },
	css: ["@/../assets/css/main.css"],
	modules: ["@nuxt/ui", "@nuxtjs/color-mode"],
	app: {
		head: {
			viewport: "width=device-width, initial-scale=1",
			meta: [{ name: "theme-color", content: "#030712" }],
			link: [{ rel: "manifest", href: "/manifest.webmanifest" },{ rel: "icon", type: "image/png", href: "/Favicon.png" }],
		},
	},
	colorMode: {
		classSuffix: "",
		preference: "dark",
		fallback: "dark",
	},
	runtimeConfig: {
		public: {
			apiBase:
				process.env.NUXT_PUBLIC_API_BASE ??
				(process.env.NODE_ENV === "development"
					? "https://localhost:7095/api"
					: "https://wze-symmetryplanner.onrender.com/api"),
			googleClientId: process.env.NUXT_PUBLIC_GOOGLE_CLIENT_ID ?? "",
		},
	},
});
