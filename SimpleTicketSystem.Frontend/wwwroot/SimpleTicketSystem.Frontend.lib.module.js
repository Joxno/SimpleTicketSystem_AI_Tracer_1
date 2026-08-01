export async function onRuntimeConfigLoaded(config) {
    try {
        const t_ConfigUrl = new URL('_blazor/_configuration', document.baseURI).href;
        const t_Response = await fetch(t_ConfigUrl);
        if (t_Response.ok) {
            const t_ServerConfig = await t_Response.json();
            const t_EnvVars = t_ServerConfig?.webAssembly?.environment;

            if (t_EnvVars && Object.keys(t_EnvVars).length > 0) {
                config.environmentVariables ??= {};
                for (const [key, value] of Object.entries(t_EnvVars)) {
                    config.environmentVariables[key] = value;
                }
            }
        }
    } catch (error) {
        console.warn('Failed to load Aspire client configuration:', error);
    }
}
