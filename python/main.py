import json
from pathlib import Path
from typing import Optional

from fastapi import FastAPI, HTTPException, Query
from pydantic import BaseModel, Field

app = FastAPI(title="Game Leaderboard API")

DATA_FILE = Path("leaderboard.json")


# Cetakan Player + validasi dasar
class Player(BaseModel):
    name: str = Field(..., min_length=1, max_length=32)
    score: int = Field(..., ge=0)
    level: int = Field(..., ge=1)


# ---------- Helper ----------
def load_from_file() -> list[dict]:
    if not DATA_FILE.exists():
        return []
    try:
        with DATA_FILE.open("r", encoding="utf-8") as f:
            data = json.load(f)
            return data if isinstance(data, list) else []
    except (json.JSONDecodeError, OSError):
        return []


def save_to_file() -> None:
    with DATA_FILE.open("w", encoding="utf-8") as f:
        json.dump(leaderboard, f, indent=2, ensure_ascii=False)


def sort_leaderboard() -> None:
    leaderboard.sort(key=lambda p: (p["score"], p["level"]), reverse=True)


def find_player_index(name: str) -> Optional[int]:
    target = name.strip().lower()
    for index, entry in enumerate(leaderboard):
        if entry["name"].strip().lower() == target:
            return index
    return None


# note book player (dimuat dari file pas server nyala)
leaderboard = load_from_file()
sort_leaderboard()


# ---------- Routes ----------
# ROUTE 1: LOAD (bisa /api/load atau /api/load?limit=10)
@app.get("/api/load")
def load_data(limit: Optional[int] = Query(default=None, ge=1, le=100)):
    print("Game meminta data leaderboard...")
    sort_leaderboard()
    if limit is not None:
        return leaderboard[:limit]
    return leaderboard


# ROUTE 2: SAVE (tambah baru / update kalau skor lebih tinggi)
@app.post("/api/save")
def save_data(player: Player):
    clean_name = player.name.strip()
    if not clean_name:
        raise HTTPException(status_code=400, detail="Nama player tidak boleh kosong.")

    idx = find_player_index(clean_name)
    changed = False
    is_new_record = False

    if idx is None:
        entry = player.model_dump()
        entry["name"] = clean_name
        leaderboard.append(entry)
        changed = True
        is_new_record = True
        message = f"Data {clean_name} berhasil ditambahkan ke server!"
        print(f"[DATA BARU] {clean_name} - skor {player.score}, level {player.level}")
    else:
        existing = leaderboard[idx]
        if player.score > existing["score"]:
            existing["name"] = clean_name
            existing["score"] = player.score
            existing["level"] = max(existing["level"], player.level)
            changed = True
            is_new_record = True
            message = f"Rekor baru! Skor {clean_name} diperbarui ke {player.score}."
            print(f"[REKOR BARU] {clean_name} - skor {player.score}, level {existing['level']}")
        else:
            if player.level > existing["level"]:
                existing["level"] = player.level
                changed = True
            message = f"Skor {clean_name} belum mengalahkan rekor ({existing['score']})."
            print(f"[SKIP] {clean_name} - skor {player.score} <= rekor {existing['score']}")

    if changed:
        sort_leaderboard()
        save_to_file()

    rank = find_player_index(clean_name) + 1
    return {
        "message": message,
        "is_new_record": is_new_record,
        "rank": rank,
    }


# ROUTE 3: CEK SATU PLAYER + RANK
@app.get("/api/player/{name}")
def get_player(name: str):
    idx = find_player_index(name)
    if idx is None:
        raise HTTPException(status_code=404, detail=f"Player '{name}' tidak ditemukan.")
    return {
        "rank": idx + 1,
        **leaderboard[idx],
    }


# ROUTE 4: HAPUS SATU PLAYER
@app.delete("/api/player/{name}")
def delete_player(name: str):
    idx = find_player_index(name)
    if idx is None:
        raise HTTPException(status_code=404, detail=f"Player '{name}' tidak ditemukan.")
    removed = leaderboard.pop(idx)
    save_to_file()
    return {"message": f"Data {removed['name']} berhasil dihapus."}


# ROUTE 5: RESET LEADERBOARD (buat testing)
@app.delete("/api/reset")
def reset_leaderboard():
    leaderboard.clear()
    save_to_file()
    return {"message": "Leaderboard berhasil di-reset."}