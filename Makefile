COMPOSE_FILE := infra/docker/docker-compose.yml
COMPOSE := docker compose -f $(COMPOSE_FILE)
BACKEND_SLN := apps/backend/HuyenLo.Backend.sln
BACKEND_PROJ := apps/backend/HuyenLo.Backend
API_URL ?= http://127.0.0.1:5080

.DEFAULT_GOAL := help
.PHONY: help up up-db down ps logs be build test smoke db-reset db-migrate db-seed db-psql db-inspect check

help: ## In danh sách lệnh tắt (mặc định khi chỉ gõ `make`)
	@echo ""
	@echo "Huyền Lộ — Lệnh thao tác nhanh (Unity, Backend, DB và kiểm tra):"
	@echo "-------------------------------------------------------------------"
	@grep -E '^[a-zA-Z0-9_-]+:.*?## ' $(MAKEFILE_LIST) | awk 'BEGIN {FS = ":.*?## "}; {printf "  make %-12s %s\n", $$1, $$2}'
	@echo ""

up: ## Bật PostgreSQL 16 + HuyenLo.Backend (Docker, cổng 5433 & 5080)
	$(COMPOSE) up -d --build --wait postgres backend

up-db: ## Chỉ bật container PostgreSQL 16 (cổng 5433)
	$(COMPOSE) up -d --wait postgres

down: ## Tắt toàn bộ container Docker (giữ lại dữ liệu DB)
	$(COMPOSE) down

ps: ## Xem trạng thái các container Docker đang chạy
	$(COMPOSE) ps

logs: ## Theo dõi log của các dịch vụ Compose
	$(COMPOSE) logs -f --tail=100

be: up-db ## Chạy HuyenLo.Backend local trực tiếp qua `dotnet run` (:5080)
	dotnet run --project $(BACKEND_PROJ) --urls http://127.0.0.1:5080

build: ## Biên dịch solution Backend (.NET 8)
	dotnet build $(BACKEND_SLN) --verbosity minimal

test: up-db ## Chạy Integration Tests của Backend với PostgreSQL 16 thật
	dotnet test $(BACKEND_SLN) --verbosity normal

smoke: ## Chạy smoke test HTTP end-to-end vào $(API_URL) (tự bật Docker nếu chưa lên)
	@if ! curl -fsS "$(API_URL)/health" >/dev/null 2>&1; then $(MAKE) up; fi
	./apps/backend/scripts/smoke_test_onl01.sh

db-reset: ## XÓA sạch volume DB và nhật ký potion + dựng lại Postgres/Backend + migrate + seed demo1..demo4 (mk: 1234)
	$(COMPOSE) down -v
	$(MAKE) up
	$(MAKE) db-inspect

db-migrate: up-db ## Chạy CLI --migrate-only áp SQL V001..V00N lên PostgreSQL
	dotnet run --project $(BACKEND_PROJ) -- --migrate-only

db-seed: up-db ## Chạy CLI --seed-only đảm bảo 4 tài khoản demo (demo1..demo4, mk: 1234) + nhân vật mẫu
	dotnet run --project $(BACKEND_PROJ) -- --seed-only

db-psql: up-db ## Mở cửa sổ psql tương tác vào DB `huyenlo`
	$(COMPOSE) exec postgres psql -U huyenlo -d huyenlo

db-inspect: up-db ## Xem nhanh accounts, characters, leases, escrows & world_loot trong PostgreSQL
	@$(COMPOSE) exec -T postgres psql -U huyenlo -d huyenlo -c "SELECT version, applied_at FROM schema_migrations ORDER BY version;"
	@$(COMPOSE) exec -T postgres psql -U huyenlo -d huyenlo -c "SELECT id, username, enabled FROM accounts ORDER BY id LIMIT 10;"
	@$(COMPOSE) exec -T postgres psql -U huyenlo -d huyenlo -c "SELECT id, name, level, class_id, head_index, gold, journey, revision FROM characters ORDER BY id LIMIT 10;"
	@$(COMPOSE) exec -T postgres psql -U huyenlo -d huyenlo -c "SELECT COUNT(*) AS active_leases FROM character_leases WHERE expires_at > NOW();"
	@$(COMPOSE) exec -T postgres psql -U huyenlo -d huyenlo -c "SELECT COUNT(*) AS open_escrows FROM pvp_escrows WHERE settled_at IS NULL;"
	@$(COMPOSE) exec -T postgres psql -U huyenlo -d huyenlo -c "SELECT COUNT(*) AS unclaimed_loot FROM world_loot WHERE claimed_by IS NULL AND expires_at > NOW();"

.PHONY: demo unity-client unity-client-windows unity-client-macos unity-client-qa unity-server
demo: ## Bật PostgreSQL, Backend và Dedicated đã build, chờ cả ba sẵn sàng
	$(COMPOSE) up -d --build --wait

unity-client-windows: ## Build Windows x64 Client phát hành
	python3 tools/build_unity.py client-windows

unity-client-macos: ## Build Client demo cho Mac Apple Silicon
	python3 tools/build_unity.py client-macos

unity-client: ## Build Linux Client phát hành
	python3 tools/build_unity.py client

unity-client-qa: ## Build Linux Client kiểm thử vào QA/Client
	python3 tools/build_unity.py client-qa

unity-server: ## Build Linux Dedicated Server
	python3 tools/build_unity.py server

check: ## Chạy kiểm tĩnh repo (doc links, tools tests, Unity .meta/GUID, git diff)
	python3 tools/check_doc_links.py
	python3 -m unittest discover -s tools/tests -v
	python3 .agents/skills/unity-csharp-scripting/scripts/check_unity_project.py apps/game-unity
	git diff --check
