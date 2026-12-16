FROM debian:bookworm-slim
RUN apt-get update \
    && apt-get install -y --no-install-recommends libgtk-3-0 ca-certificates socat \
    && rm -rf /var/lib/apt/lists/*
ENV HOME=/var/lib/huyenlo
RUN mkdir -p "$HOME/potions" && chown -R 10001:10001 "$HOME"
COPY start.sh /usr/local/bin/start.sh
USER 10001:10001
WORKDIR /game
ENTRYPOINT ["bash", "/usr/local/bin/start.sh"]
