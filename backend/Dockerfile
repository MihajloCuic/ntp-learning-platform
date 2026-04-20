# ---- Stage 1: Build ----
FROM rust:1.88-slim AS builder

ARG SERVICE_NAME

WORKDIR /app

# Install build dependencies
RUN apt-get update && apt-get install -y pkg-config libssl-dev && rm -rf /var/lib/apt/lists/*

# Copy workspace manifest and lock file first for dependency caching
COPY Cargo.toml Cargo.lock ./

# Copy all service manifests (needed for workspace resolution)
COPY auth_service/Cargo.toml auth_service/Cargo.toml
COPY user_service/Cargo.toml user_service/Cargo.toml
COPY course_service/Cargo.toml course_service/Cargo.toml
COPY exam_service/Cargo.toml exam_service/Cargo.toml
COPY notification_service/Cargo.toml notification_service/Cargo.toml
COPY shared/Cargo.toml shared/Cargo.toml

# Create dummy source files so cargo can resolve and cache dependencies
RUN mkdir -p auth_service/src user_service/src course_service/src exam_service/src notification_service/src shared/src && \
    echo "fn main() {}" > auth_service/src/main.rs && \
    echo "fn main() {}" > user_service/src/main.rs && \
    echo "fn main() {}" > course_service/src/main.rs && \
    echo "fn main() {}" > exam_service/src/main.rs && \
    echo "fn main() {}" > notification_service/src/main.rs && \
    echo "" > shared/src/lib.rs

# Build dependencies only (this layer gets cached)
RUN cargo build --release --workspace

# Remove dummy builds
RUN rm -rf auth_service/src user_service/src course_service/src exam_service/src notification_service/src shared/src
RUN rm -f target/release/deps/auth_service* \
         target/release/deps/user_service* \
         target/release/deps/course_service* \
         target/release/deps/exam_service* \
         target/release/deps/notification_service* \
         target/release/deps/shared* \
         target/release/deps/libshared*

# Copy actual source code
COPY . .

# Build the specified service
RUN cargo build --release --bin ${SERVICE_NAME}

# ---- Stage 2: Runtime ----
FROM debian:bookworm-slim AS runtime

ARG SERVICE_NAME

RUN apt-get update && apt-get install -y ca-certificates libssl3 tzdata && rm -rf /var/lib/apt/lists/*

RUN useradd --create-home appuser && \
    mkdir -p /app/uploads && \
    chown appuser:appuser /app/uploads
USER appuser

COPY --from=builder /app/target/release/${SERVICE_NAME} /usr/local/bin/service

EXPOSE 8080

CMD ["service"]
