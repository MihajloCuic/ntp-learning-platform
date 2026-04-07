pub struct AppConfig {
    pub database_url: String,
    pub service_port: u16,
}

impl AppConfig {
    pub fn from_env() -> Self {
        Self {
            database_url: std::env::var("DATABASE_URL")
                .expect("DATABASE_URL must be set"),
            service_port: std::env::var("SERVICE_PORT")
                .unwrap_or_else(|_| "8080".to_string())
                .parse()
                .expect("SERVICE_PORT must be a valid port number"),
        }
    }
}
