using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.ComponentModel;

namespace HundredWonArcade.Core;

/// <summary>Screen text in 8 languages. Game titles stay as MAME's own English names.</summary>
public static class Strings
{
    public static readonly (string Code, string Label)[] Languages =
    {
        ("ko", "한국어"), ("en", "English"), ("ja", "日本語"), ("ru", "Русский"),
        ("es", "Español"), ("zh", "中文"), ("fr", "Français"), ("pt", "Português"),
    };

    // key -> ko, en, ja, ru, es, zh, fr, pt
    static readonly Dictionary<string, string[]> T = new()
    {
        ["tagline"] = new[] { "한 판 100원, 그 시절 오락실 그대로", "One play, 100 won. The arcade, just like back then.", "1プレイ100ウォン、あの頃のゲーセンそのまま", "Одна игра — 100 вон. Аркада, как в детстве.", "Una partida, 100 wones. Los recreativos de siempre.", "一局100韩元，原汁原味的街机厅", "Une partie, 100 wons. La salle d'arcade d'antan.", "Uma ficha, 100 wons. O fliperama de antigamente." },
        ["search"] = new[] { "게임 이름·롬·제조사·연도 검색 (Ctrl+F)", "Search game, ROM, maker, year (Ctrl+F)", "ゲーム名・ROM・メーカー・年で検索 (Ctrl+F)", "Поиск: игра, ROM, производитель, год (Ctrl+F)", "Buscar juego, ROM, fabricante, año (Ctrl+F)", "搜索游戏名、ROM、厂商、年份 (Ctrl+F)", "Rechercher jeu, ROM, fabricant, année (Ctrl+F)", "Buscar jogo, ROM, fabricante, ano (Ctrl+F)" },
        ["list"] = new[] { "목록", "List", "リスト", "Список", "Lista", "列表", "Liste", "Lista" },
        ["card"] = new[] { "카드", "Cards", "カード", "Карточки", "Tarjetas", "卡片", "Cartes", "Cartões" },
        ["all"] = new[] { "전체 게임", "All games", "全ゲーム", "Все игры", "Todos", "全部游戏", "Tous les jeux", "Todos os jogos" },
        ["owned"] = new[] { "보유 게임", "Available", "所持ゲーム", "Доступные", "Disponibles", "已有游戏", "Disponibles", "Disponíveis" },
        ["parents"] = new[] { "원본만", "Parents only", "オリジナルのみ", "Только оригиналы", "Solo originales", "仅原版", "Originaux seulement", "Só originais" },
        ["colName"] = new[] { "게임 이름", "Game", "ゲーム名", "Игра", "Juego", "游戏名", "Jeu", "Jogo" },
        ["colRom"] = new[] { "롬", "ROM", "ROM", "ROM", "ROM", "ROM", "ROM", "ROM" },
        ["colMaker"] = new[] { "제조사", "Manufacturer", "メーカー", "Производитель", "Fabricante", "厂商", "Fabricant", "Fabricante" },
        ["colYear"] = new[] { "연도", "Year", "年", "Год", "Año", "年份", "Année", "Ano" },
        ["players"] = new[] { "{0}인 플레이", "{0} players", "{0}人プレイ", "Игроков: {0}", "{0} jugadores", "{0}人游戏", "{0} joueurs", "{0} jogadores" },
        ["vertical"] = new[] { "세로 화면", "Vertical screen", "縦画面", "Вертикальный экран", "Pantalla vertical", "竖屏", "Écran vertical", "Tela vertical" },
        ["status_good"] = new[] { "잘 작동함", "Works well", "正常に動作", "Работает хорошо", "Funciona bien", "运行良好", "Fonctionne bien", "Funciona bem" },
        ["status_imperfect"] = new[] { "일부 문제 있음", "Minor issues", "一部問題あり", "Есть недочёты", "Con fallos menores", "有小问题", "Quelques défauts", "Pequenos problemas" },
        ["status_preliminary"] = new[] { "아직 작동 안 함", "Not working yet", "まだ動作しない", "Пока не работает", "Aún no funciona", "暂不可用", "Ne fonctionne pas encore", "Ainda não funciona" },
        ["needsChd"] = new[] { "CHD 디스크 파일이 필요해요", "Needs a CHD disk file", "CHDディスクファイルが必要です", "Нужен файл диска CHD", "Necesita un archivo de disco CHD", "需要CHD磁盘文件", "Nécessite un fichier disque CHD", "Precisa de um arquivo de disco CHD" },
        ["notOwned"] = new[] { "롬 파일이 없어요", "ROM file not found", "ROMファイルがありません", "Файл ROM не найден", "No se encontró el ROM", "未找到ROM文件", "Fichier ROM introuvable", "Arquivo ROM não encontrado" },
        ["noSelection"] = new[] { "게임을 골라 주세요", "Pick a game", "ゲームを選んでください", "Выберите игру", "Elige un juego", "请选择游戏", "Choisissez un jeu", "Escolha um jogo" },
        ["setupTitle"] = new[] { "처음 오셨네요!", "Welcome!", "ようこそ！", "Добро пожаловать!", "¡Bienvenido!", "欢迎！", "Bienvenue !", "Bem-vindo!" },
        ["setupBody"] = new[] { "mame.exe 위치만 알려주시면 끝이에요.\n롬 파일은 마메의 roms 폴더(또는 mame.ini의 rompath)에서 찾아요.", "Just show me where mame.exe is.\nROMs are read from MAME's roms folder (or the rompath in mame.ini).", "mame.exe の場所を教えてください。\nROMはMAMEのromsフォルダ（またはmame.iniのrompath）から読み込みます。", "Укажите, где находится mame.exe.\nROM читаются из папки roms (или rompath в mame.ini).", "Solo indica dónde está mame.exe.\nLos ROM se leen de la carpeta roms de MAME (o del rompath de mame.ini).", "只需告诉我 mame.exe 的位置。\nROM 从 MAME 的 roms 文件夹（或 mame.ini 中的 rompath）读取。", "Indiquez simplement où se trouve mame.exe.\nLes ROM sont lues dans le dossier roms de MAME (ou le rompath de mame.ini).", "É só mostrar onde está o mame.exe.\nAs ROMs são lidas da pasta roms do MAME (ou do rompath no mame.ini)." },
        ["setupFind"] = new[] { "mame.exe 찾기", "Find mame.exe", "mame.exe を探す", "Найти mame.exe", "Buscar mame.exe", "查找 mame.exe", "Trouver mame.exe", "Procurar mame.exe" },
        ["setupOk"] = new[] { "시작하기", "Let's go", "はじめる", "Начать", "Empezar", "开始", "C'est parti", "Começar" },
        ["setupNotFound"] = new[] { "아직 mame.exe를 찾지 못했어요", "mame.exe not found yet", "mame.exe がまだ見つかりません", "mame.exe пока не найден", "Aún no se encontró mame.exe", "尚未找到 mame.exe", "mame.exe introuvable pour l'instant", "mame.exe ainda não encontrado" },
        ["setupFound"] = new[] { "찾았어요: {0}", "Found: {0}", "見つかりました: {0}", "Найден: {0}", "Encontrado: {0}", "已找到：{0}", "Trouvé : {0}", "Encontrado: {0}" },
        ["loading"] = new[] { "게임 목록을 만드는 중… (처음 한 번만 10~30초 걸려요)", "Building the game list… (first time only, 10–30 s)", "ゲームリストを作成中…（初回のみ10〜30秒）", "Составляю список игр… (только в первый раз, 10–30 с)", "Creando la lista de juegos… (solo la primera vez, 10–30 s)", "正在生成游戏列表…（仅首次，10–30秒）", "Création de la liste des jeux… (première fois seulement, 10–30 s)", "Criando a lista de jogos… (só na primeira vez, 10–30 s)" },
        ["loadingCount"] = new[] { "기계 {0:N0}개 읽음", "{0:N0} machines read", "{0:N0}台を読み込み", "Прочитано машин: {0:N0}", "{0:N0} máquinas leídas", "已读取 {0:N0} 台", "{0:N0} machines lues", "{0:N0} máquinas lidas" },
        ["scanning"] = new[] { "롬 폴더를 확인하는 중…", "Checking ROM folders…", "ROMフォルダを確認中…", "Проверяю папки ROM…", "Revisando carpetas de ROM…", "正在检查ROM文件夹…", "Vérification des dossiers ROM…", "Verificando pastas de ROM…" },
        ["ready"] = new[] { "게임 {0:N0}개 · 보유 {1:N0}개 · MAME {2}", "{0:N0} games · {1:N0} available · MAME {2}", "{0:N0}ゲーム・所持{1:N0}・MAME {2}", "Игр: {0:N0} · доступно: {1:N0} · MAME {2}", "{0:N0} juegos · {1:N0} disponibles · MAME {2}", "{0:N0}款游戏 · 已有{1:N0}款 · MAME {2}", "{0:N0} jeux · {1:N0} disponibles · MAME {2}", "{0:N0} jogos · {1:N0} disponíveis · MAME {2}" },
        ["results"] = new[] { "{0:N0}개", "{0:N0} games", "{0:N0}件", "{0:N0} игр", "{0:N0} juegos", "{0:N0}款", "{0:N0} jeux", "{0:N0} jogos" },
        ["running"] = new[] { "실행 중: {0}", "Running: {0}", "実行中: {0}", "Запущено: {0}", "Ejecutando: {0}", "运行中：{0}", "En cours : {0}", "Rodando: {0}" },
        ["exited"] = new[] { "끝났어요: {0}", "Finished: {0}", "終了: {0}", "Завершено: {0}", "Terminado: {0}", "已结束：{0}", "Terminé : {0}", "Encerrado: {0}" },
        ["launchFail"] = new[] { "실행하지 못했어요: {0} (마메 메시지를 확인해 주세요)", "Couldn't start: {0} (check MAME's message)", "起動できませんでした: {0}（MAMEのメッセージを確認）", "Не удалось запустить: {0} (см. сообщение MAME)", "No se pudo iniciar: {0} (revisa el mensaje de MAME)", "无法启动：{0}（请查看MAME提示）", "Impossible de lancer : {0} (voir le message de MAME)", "Não foi possível iniciar: {0} (veja a mensagem do MAME)" },
        ["mameFail"] = new[] { "마메를 실행하지 못했어요. mame.exe 위치를 다시 확인해 주세요.", "Couldn't run MAME. Please check where mame.exe is.", "MAMEを実行できませんでした。mame.exe の場所を確認してください。", "Не удалось запустить MAME. Проверьте путь к mame.exe.", "No se pudo ejecutar MAME. Revisa dónde está mame.exe.", "无法运行MAME，请检查 mame.exe 的位置。", "Impossible d'exécuter MAME. Vérifiez l'emplacement de mame.exe.", "Não foi possível executar o MAME. Verifique onde está o mame.exe." },
        ["rebuild"] = new[] { "게임 목록 새로 만들기", "Rebuild game list", "ゲームリストを作り直す", "Пересоздать список игр", "Recrear lista de juegos", "重建游戏列表", "Reconstruire la liste", "Recriar lista de jogos" },
        ["settings"] = new[] { "마메 위치 바꾸기", "Change MAME location", "MAMEの場所を変更", "Изменить путь к MAME", "Cambiar ubicación de MAME", "更改MAME位置", "Changer l'emplacement de MAME", "Mudar local do MAME" },
        ["theme_paper"] = new[] { "종이", "Paper", "紙", "Бумага", "Papel", "纸张", "Papier", "Papel" },
        ["theme_night"] = new[] { "밤", "Night", "夜", "Ночь", "Noche", "夜晚", "Nuit", "Noite" },
        ["theme_mint"] = new[] { "민트", "Mint", "ミント", "Мята", "Menta", "薄荷", "Menthe", "Menta" },
        ["theme_pink"] = new[] { "핑크", "Pink", "ピンク", "Розовый", "Rosa", "粉色", "Rose", "Rosa" },
        ["bgMenu"] = new[] { "배경 바꾸기", "Change background", "背景を変更", "Сменить фон", "Cambiar fondo", "更换背景", "Changer le fond", "Mudar fundo" },
        ["bgTitle"] = new[] { "배경 고르기", "Pick a background", "背景を選ぶ", "Выберите фон", "Elige un fondo", "选择背景", "Choisir un fond", "Escolha um fundo" },
        ["bgHint"] = new[] { "backgrounds 폴더에 그림(png, jpg, bmp)을 넣으면 여기에 나와요.", "Put pictures (png, jpg, bmp) in the backgrounds folder and they show up here.", "backgroundsフォルダに画像（png, jpg, bmp）を入れるとここに表示されます。", "Положите картинки (png, jpg, bmp) в папку backgrounds — они появятся здесь.", "Pon imágenes (png, jpg, bmp) en la carpeta backgrounds y aparecerán aquí.", "把图片（png、jpg、bmp）放进 backgrounds 文件夹，就会显示在这里。", "Placez des images (png, jpg, bmp) dans le dossier backgrounds : elles apparaîtront ici.", "Coloque imagens (png, jpg, bmp) na pasta backgrounds e elas aparecem aqui." },
        ["bgNone"] = new[] { "배경 없음", "No background", "背景なし", "Без фона", "Sin fondo", "无背景", "Aucun fond", "Sem fundo" },
        ["bgTile"] = new[] { "타일 (반복)", "Tile (repeat)", "タイル（繰り返し）", "Плитка (повтор)", "Mosaico (repetir)", "平铺（重复）", "Mosaïque (répéter)", "Ladrilho (repetir)" },
        ["bgFill"] = new[] { "화면 채우기", "Fill screen", "画面いっぱい", "Заполнить", "Llenar pantalla", "填满屏幕", "Remplir l'écran", "Preencher tela" },
        ["bgStretch"] = new[] { "늘리기", "Stretch", "引き伸ばし", "Растянуть", "Estirar", "拉伸", "Étirer", "Esticar" },
        ["bgDim"] = new[] { "배경 어둡게", "Dim background", "背景を暗く", "Затемнить фон", "Oscurecer fondo", "背景变暗", "Assombrir le fond", "Escurecer fundo" },
        ["bgOpen"] = new[] { "폴더 열기", "Open folder", "フォルダを開く", "Открыть папку", "Abrir carpeta", "打开文件夹", "Ouvrir le dossier", "Abrir pasta" },
        ["bgReload"] = new[] { "새로고침", "Refresh", "再読み込み", "Обновить", "Actualizar", "刷新", "Actualiser", "Atualizar" },
        ["bgClose"] = new[] { "닫기", "Close", "閉じる", "Закрыть", "Cerrar", "关闭", "Fermer", "Fechar" },
        ["rescan"] = new[] { "롬 다시 확인", "Re-check ROMs", "ROMを再確認", "Перепроверить ROM", "Revisar ROM de nuevo", "重新检查ROM", "Revérifier les ROM", "Verificar ROMs de novo" },
        ["fFav"] = new[] { "즐겨찾기", "Favorites", "お気に入り", "Избранное", "Favoritos", "收藏", "Favoris", "Favoritos" },
        ["fRecent"] = new[] { "최근 플레이", "Recently played", "最近プレイ", "Недавние", "Jugados hace poco", "最近游玩", "Joués récemment", "Jogados recentemente" },
        ["fGenre"] = new[] { "장르", "Genre", "ジャンル", "Жанр", "Género", "类型", "Genre", "Gênero" },
        ["fNoCatver"] = new[] { "catver.ini 필요", "needs catver.ini", "catver.iniが必要", "нужен catver.ini", "requiere catver.ini", "需要 catver.ini", "catver.ini requis", "precisa de catver.ini" },
        ["fMaker"] = new[] { "제조사", "Manufacturer", "メーカー", "Производитель", "Fabricante", "厂商", "Fabricant", "Fabricante" },
        ["fOther"] = new[] { "기타", "Other", "その他", "Другие", "Otros", "其他", "Autres", "Outros" },
        ["fYear"] = new[] { "연도", "Year", "年", "Год", "Año", "年份", "Année", "Ano" },
        ["fYearUnknown"] = new[] { "연도 미상", "Unknown year", "年不明", "Год неизвестен", "Año desconocido", "年份不详", "Année inconnue", "Ano desconhecido" },
        ["fDecade"] = new[] { "{0}년대", "{0}s", "{0}年代", "{0}-е", "Años {0}", "{0}年代", "Années {0}", "Anos {0}" },
        ["fPlayers"] = new[] { "인원수", "Players", "プレイ人数", "Игроки", "Jugadores", "人数", "Joueurs", "Jogadores" },
        ["fOrient"] = new[] { "화면 방향", "Screen", "画面の向き", "Экран", "Pantalla", "屏幕方向", "Écran", "Tela" },
        ["fHoriz"] = new[] { "가로 화면", "Horizontal", "横画面", "Горизонтальный", "Horizontal", "横屏", "Horizontal", "Horizontal" },
        ["fVert"] = new[] { "세로 화면", "Vertical", "縦画面", "Вертикальный", "Vertical", "竖屏", "Vertical", "Vertical" },
        ["fControls"] = new[] { "조작 방식", "Controls", "操作方法", "Управление", "Controles", "操作方式", "Commandes", "Controles" },
        ["ctl_joy"] = new[] { "조이스틱", "Joystick", "ジョイスティック", "Джойстик", "Joystick", "摇杆", "Joystick", "Joystick" },
        ["ctl_stick"] = new[] { "아날로그 스틱", "Analog stick", "アナログスティック", "Аналоговый стик", "Palanca analógica", "模拟摇杆", "Stick analogique", "Alavanca analógica" },
        ["ctl_lightgun"] = new[] { "건 슈팅", "Light gun", "ガンシューティング", "Световой пистолет", "Pistola de luz", "光枪", "Pistolet optique", "Pistola de luz" },
        ["ctl_trackball"] = new[] { "트랙볼", "Trackball", "トラックボール", "Трекбол", "Trackball", "轨迹球", "Trackball", "Trackball" },
        ["ctl_dial"] = new[] { "다이얼", "Dial", "ダイヤル", "Крутилка", "Dial", "旋钮", "Molette", "Dial" },
        ["ctl_paddle"] = new[] { "패들 (핸들)", "Paddle / wheel", "パドル（ハンドル）", "Руль / пэдл", "Volante / paleta", "方向盘", "Volant / paddle", "Volante / paddle" },
        ["ctl_pedal"] = new[] { "페달", "Pedal", "ペダル", "Педаль", "Pedal", "踏板", "Pédale", "Pedal" },
        ["ctl_buttons"] = new[] { "버튼만", "Buttons only", "ボタンのみ", "Только кнопки", "Solo botones", "仅按键", "Boutons seuls", "Só botões" },
        ["ctl_keypad"] = new[] { "키패드", "Keypad", "キーパッド", "Клавиатура", "Teclado numérico", "小键盘", "Pavé numérique", "Teclado numérico" },
        ["ctl_mahjong"] = new[] { "마작", "Mahjong", "麻雀", "Маджонг", "Mahjong", "麻将", "Mahjong", "Mahjong" },
        ["fMy"] = new[] { "내 폴더", "My folders", "マイフォルダ", "Мои папки", "Mis carpetas", "我的文件夹", "Mes dossiers", "Minhas pastas" },
        ["mFavAdd"] = new[] { "즐겨찾기에 넣기", "Add to favorites", "お気に入りに追加", "В избранное", "Añadir a favoritos", "加入收藏", "Ajouter aux favoris", "Adicionar aos favoritos" },
        ["mFavRemove"] = new[] { "즐겨찾기에서 빼기", "Remove from favorites", "お気に入りから外す", "Убрать из избранного", "Quitar de favoritos", "取消收藏", "Retirer des favoris", "Remover dos favoritos" },
        ["mAddTo"] = new[] { "내 폴더에 넣기", "Add to my folder", "マイフォルダに入れる", "Добавить в папку", "Añadir a mi carpeta", "加入我的文件夹", "Ajouter à un dossier", "Adicionar à pasta" },
        ["mRemoveFrom"] = new[] { "이 폴더에서 빼기", "Remove from this folder", "このフォルダから外す", "Убрать из этой папки", "Quitar de esta carpeta", "从此文件夹移除", "Retirer de ce dossier", "Remover desta pasta" },
        ["mNewFolder"] = new[] { "새 폴더…", "New folder…", "新しいフォルダ…", "Новая папка…", "Nueva carpeta…", "新建文件夹…", "Nouveau dossier…", "Nova pasta…" },
        ["mNewSub"] = new[] { "안에 새 폴더…", "New folder inside…", "中に新しいフォルダ…", "Новая папка внутри…", "Nueva carpeta dentro…", "在此新建文件夹…", "Nouveau sous-dossier…", "Nova pasta dentro…" },
        ["mRename"] = new[] { "이름 바꾸기…", "Rename…", "名前を変更…", "Переименовать…", "Renombrar…", "重命名…", "Renommer…", "Renomear…" },
        ["mDelete"] = new[] { "폴더 지우기", "Delete folder", "フォルダを削除", "Удалить папку", "Eliminar carpeta", "删除文件夹", "Supprimer le dossier", "Excluir pasta" },
        ["mImport"] = new[] { "M+GUI 폴더 가져오기…", "Import M+GUI / MAMEUI folders…", "M+GUI フォルダを読み込む…", "Импорт папок M+GUI…", "Importar carpetas M+GUI…", "导入 M+GUI 文件夹…", "Importer des dossiers M+GUI…", "Importar pastas M+GUI…" },
        ["askFolderName"] = new[] { "폴더 이름", "Folder name", "フォルダ名", "Имя папки", "Nombre de la carpeta", "文件夹名称", "Nom du dossier", "Nome da pasta" },
        ["askDelete"] = new[] { "'{0}' 폴더를 지울까요?\n안에 있는 작은 폴더도 함께 지워져요. 게임 파일은 지워지지 않아요.", "Delete the folder '{0}'?\nFolders inside it go too. Game files are not touched.", "フォルダ「{0}」を削除しますか？\n中のフォルダも消えます。ゲームファイルは消えません。", "Удалить папку «{0}»?\nВложенные папки тоже удалятся. Файлы игр не затрагиваются.", "¿Eliminar la carpeta «{0}»?\nTambién se eliminan sus subcarpetas. Los archivos de juego no se tocan.", "删除文件夹“{0}”？\n里面的文件夹也会删除，游戏文件不受影响。", "Supprimer le dossier « {0} » ?\nSes sous-dossiers aussi. Les fichiers de jeu ne sont pas touchés.", "Excluir a pasta '{0}'?\nAs pastas dentro dela também. Os arquivos de jogo não são tocados." },
        ["nameTaken"] = new[] { "같은 이름의 폴더가 이미 있어요", "A folder with that name already exists", "同じ名前のフォルダがあります", "Папка с таким именем уже есть", "Ya existe una carpeta con ese nombre", "已存在同名文件夹", "Un dossier de ce nom existe déjà", "Já existe uma pasta com esse nome" },
        ["imported"] = new[] { "폴더 {0}개, 게임 {1}개를 가져왔어요", "Imported {0} folders, {1} games", "{0}フォルダ・{1}ゲームを読み込みました", "Импортировано папок: {0}, игр: {1}", "Importadas {0} carpetas, {1} juegos", "已导入 {0} 个文件夹、{1} 款游戏", "{0} dossiers et {1} jeux importés", "Importadas {0} pastas, {1} jogos" },
        ["playStats"] = new[] { "플레이 {0}회 · 마지막 {1}", "Played {0}× · last {1}", "{0}回プレイ・最終 {1}", "Сыграно {0} раз · последний раз {1}", "Jugado {0} veces · última {1}", "已玩 {0} 次 · 上次 {1}", "Joué {0} fois · dernière {1}", "Jogado {0} vezes · última {1}" },
        ["neverPlayed"] = new[] { "아직 안 해 봤어요", "Not played yet", "まだ遊んでいません", "Ещё не играли", "Aún sin jugar", "尚未玩过", "Jamais joué", "Ainda não jogado" },
        ["ok"] = new[] { "확인", "OK", "OK", "OK", "Aceptar", "确定", "OK", "OK" },
        ["cancel"] = new[] { "취소", "Cancel", "キャンセル", "Отмена", "Cancelar", "取消", "Annuler", "Cancelar" },
        ["favTip"] = new[] { "즐겨찾기 (Ctrl+D)", "Favorite (Ctrl+D)", "お気に入り (Ctrl+D)", "Избранное (Ctrl+D)", "Favorito (Ctrl+D)", "收藏 (Ctrl+D)", "Favori (Ctrl+D)", "Favorito (Ctrl+D)" },
        ["langTip"] = new[] { "언어", "Language", "言語", "Язык", "Idioma", "语言", "Langue", "Idioma" },
        ["fEverything"] = new[] { "전체 목록", "Everything", "すべて", "Все", "Todo", "全部", "Tout", "Tudo" },
        ["addedTo"] = new[] { "{0} → {1} 폴더에 넣었어요", "Added {0} → {1}", "{0} → {1} に入れました", "{0} → добавлено в {1}", "{0} → añadido a {1}", "已把 {0} 加入 {1}", "{0} → ajouté à {1}", "{0} → adicionado a {1}" },
        ["art_video"] = new[] { "영상", "Video", "動画", "Видео", "Vídeo", "视频", "Vidéo", "Vídeo" },
        ["art_snap"] = new[] { "스냅샷", "Snapshot", "スナップ", "Скриншот", "Captura", "截图", "Capture", "Captura" },
        ["art_titles"] = new[] { "타이틀", "Title", "タイトル", "Титул", "Título", "标题画面", "Titre", "Título" },
        ["art_cabinets"] = new[] { "캐비닛", "Cabinet", "筐体", "Корпус", "Mueble", "机台", "Borne", "Gabinete" },
        ["art_flyers"] = new[] { "포스터", "Flyer", "チラシ", "Флаер", "Folleto", "宣传单", "Flyer", "Folheto" },
        ["art_marquees"] = new[] { "마퀴", "Marquee", "マーキー", "Маркиза", "Marquesina", "灯箱", "Fronton", "Letreiro" },
        ["art_pcb"] = new[] { "기판", "PCB", "基板", "Плата", "Placa", "基板", "Carte", "Placa" },
        ["art_cpanel"] = new[] { "조종장치", "Controls", "操作パネル", "Пульт", "Panel", "操作面板", "Panneau", "Painel" },
        ["tab_info"] = new[] { "정보", "Info", "情報", "Инфо", "Info", "信息", "Infos", "Info" },
        ["tab_history"] = new[] { "역사", "History", "歴史", "История", "Historia", "历史", "Historique", "História" },
        ["tab_cmd"] = new[] { "기술표", "Move list", "技表", "Приёмы", "Movimientos", "出招表", "Coups", "Golpes" },
        ["tab_story"] = new[] { "스토리", "Story", "ストーリー", "Сюжет", "Historia", "故事", "Histoire", "História" },
        ["noText"] = new[] { "{0} 파일이 없거나, 이 게임 내용이 없어요.", "No {0} file, or nothing for this game.", "{0}ファイルがないか、このゲームの情報がありません。", "Нет файла {0} или данных для этой игры.", "No hay archivo {0} o no tiene datos de este juego.", "没有 {0} 文件，或没有此游戏的内容。", "Pas de fichier {0}, ou rien pour ce jeu.", "Sem arquivo {0}, ou nada para este jogo." },
        ["mImportNames"] = new[] { "게임 이름 목록 가져오기 ({0})…", "Import game titles ({0})…", "ゲーム名リストを読み込む（{0}）…", "Импорт названий игр ({0})…", "Importar títulos ({0})…", "导入游戏名称（{0}）…", "Importer les titres ({0})…", "Importar títulos ({0})…" },
        ["namesImported"] = new[] { "게임 이름 {0:N0}개를 가져왔어요", "Imported {0:N0} game titles", "ゲーム名 {0:N0}件を読み込みました", "Импортировано названий: {0:N0}", "Se importaron {0:N0} títulos", "已导入 {0:N0} 个游戏名称", "{0:N0} titres importés", "{0:N0} títulos importados" },
        ["namesNone"] = new[] { "가져올 이름을 찾지 못했어요. 이 파일을 Claude에게 보내 주시면 형식을 맞춰 드려요.", "No titles found in that file. Send it to Claude so the format can be added.", "名前が見つかりませんでした。ファイルを Claude に送ってください。", "Названия не найдены. Отправьте файл Claude, чтобы добавить этот формат.", "No se encontraron títulos. Envía el archivo a Claude para añadir el formato.", "未找到名称。请把文件发给 Claude 以支持该格式。", "Aucun titre trouvé. Envoyez le fichier à Claude pour ajouter ce format.", "Nenhum título encontrado. Envie o arquivo ao Claude para adicionar o formato." },
        ["mArtRoot"] = new[] { "그림·영상 폴더 고르기…", "Choose artwork / video folder…", "画像・動画フォルダを選ぶ…", "Папка с картинками и видео…", "Elegir carpeta de imágenes y vídeos…", "选择图片/视频文件夹…", "Dossier d'images et vidéos…", "Escolher pasta de imagens e vídeos…" },
        ["artRootSet"] = new[] { "그림·영상 폴더: {0}", "Artwork folder: {0}", "画像フォルダ: {0}", "Папка картинок: {0}", "Carpeta de imágenes: {0}", "图片文件夹：{0}", "Dossier d'images : {0}", "Pasta de imagens: {0}" },
        ["random"] = new[] { "랜덤", "Random", "ランダム", "Случайная", "Aleatorio", "随机", "Au hasard", "Aleatório" },
        ["randomTip"] = new[] { "랜덤 게임 (Ctrl+R)", "Random game (Ctrl+R)", "ランダム (Ctrl+R)", "Случайная игра (Ctrl+R)", "Juego aleatorio (Ctrl+R)", "随机游戏 (Ctrl+R)", "Jeu au hasard (Ctrl+R)", "Jogo aleatório (Ctrl+R)" },
        ["auditOne"] = new[] { "이 게임 롬 검사", "Check this game's ROMs", "このゲームのROMを検査", "Проверить ROM этой игры", "Revisar ROM de este juego", "检查此游戏ROM", "Vérifier les ROM de ce jeu", "Verificar ROMs deste jogo" },
        ["auditAll"] = new[] { "보유 게임 전체 롬 검사", "Check ROMs of all available games", "所持ゲームのROMを全部検査", "Проверить ROM всех доступных игр", "Revisar ROM de todos los disponibles", "检查全部已有游戏ROM", "Vérifier toutes les ROM disponibles", "Verificar ROMs de todos os disponíveis" },
        ["auditing"] = new[] { "롬 검사 중… {0:N0} / {1:N0}", "Checking ROMs… {0:N0} / {1:N0}", "ROM検査中… {0:N0} / {1:N0}", "Проверка ROM… {0:N0} / {1:N0}", "Revisando ROM… {0:N0} / {1:N0}", "正在检查ROM… {0:N0} / {1:N0}", "Vérification… {0:N0} / {1:N0}", "Verificando ROMs… {0:N0} / {1:N0}" },
        ["auditDone"] = new[] { "롬 검사 끝: 정상 {0:N0} · 문제 {1:N0}", "ROM check done: {0:N0} OK · {1:N0} with problems", "ROM検査完了: 正常 {0:N0}・問題 {1:N0}", "Проверка окончена: OK {0:N0} · с ошибками {1:N0}", "Revisión terminada: {0:N0} bien · {1:N0} con problemas", "检查完成：正常 {0:N0} · 有问题 {1:N0}", "Vérification finie : {0:N0} OK · {1:N0} à problème", "Verificação concluída: {0:N0} OK · {1:N0} com problemas" },
        ["auditStop"] = new[] { "멈추기", "Stop", "中止", "Стоп", "Detener", "停止", "Arrêter", "Parar" },
        ["audit_good"] = new[] { "롬 정상", "ROMs OK", "ROM正常", "ROM в порядке", "ROM correctos", "ROM正常", "ROM OK", "ROMs OK" },
        ["audit_bad"] = new[] { "롬 문제 있음", "ROM problems", "ROMに問題あり", "Ошибки в ROM", "ROM con problemas", "ROM有问题", "ROM à problème", "ROMs com problemas" },
        ["audit_missing"] = new[] { "롬 파일을 찾지 못함", "ROM set not found", "ROMセットが見つかりません", "Набор ROM не найден", "No se encontró el ROM", "未找到ROM", "ROM introuvable", "ROM não encontrada" },
        ["fAuditBad"] = new[] { "롬 문제 있음", "ROM problems", "ROMに問題あり", "Ошибки в ROM", "ROM con problemas", "ROM有问题", "ROM à problème", "ROMs com problemas" },
        ["playStart"] = new[] { "▶ 시작", "▶ Start", "▶ 開始", "▶ Играть", "▶ Jugar", "▶ 开始", "▶ Jouer", "▶ Jogar" },
        ["recStart"] = new[] { "● 녹화하며 시작", "● Start and record", "● 録画して開始", "● Играть с записью", "● Jugar y grabar", "● 开始并录制", "● Jouer et enregistrer", "● Jogar e gravar" },
        ["recording"] = new[] { "녹화 중: {0}", "Recording: {0}", "録画中: {0}", "Запись: {0}", "Grabando: {0}", "录制中：{0}", "Enregistrement : {0}", "Gravando: {0}" },
        ["recSaved"] = new[] { "녹화 저장됨: {0}", "Recording saved: {0}", "録画を保存: {0}", "Запись сохранена: {0}", "Grabación guardada: {0}", "录制已保存：{0}", "Enregistrement sauvé : {0}", "Gravação salva: {0}" },
        ["recMenu"] = new[] { "녹화 목록…", "Recordings…", "録画リスト…", "Записи…", "Grabaciones…", "录制列表…", "Enregistrements…", "Gravações…" },
        ["recTitle"] = new[] { "녹화 목록", "Recordings", "録画リスト", "Записи", "Grabaciones", "录制列表", "Enregistrements", "Gravações" },
        ["recEmpty"] = new[] { "아직 녹화가 없어요. START 옆 ▾ → 녹화하며 시작", "No recordings yet. Use ▾ next to START → Start and record", "まだ録画がありません。STARTの横の ▾ → 録画して開始", "Записей пока нет. ▾ рядом со START → Играть с записью", "Aún no hay grabaciones. ▾ junto a START → Jugar y grabar", "还没有录制。START 旁的 ▾ → 开始并录制", "Aucun enregistrement. ▾ à côté de START → Jouer et enregistrer", "Nenhuma gravação ainda. ▾ ao lado de START → Jogar e gravar" },
        ["recMake"] = new[] { "영상 만들기", "Make video", "動画を作る", "Сделать видео", "Crear vídeo", "生成视频", "Créer la vidéo", "Criar vídeo" },
        ["recDelete"] = new[] { "지우기", "Delete", "削除", "Удалить", "Eliminar", "删除", "Supprimer", "Excluir" },
        ["recOpen"] = new[] { "폴더 열기", "Open folder", "フォルダを開く", "Открыть папку", "Abrir carpeta", "打开文件夹", "Ouvrir le dossier", "Abrir pasta" },
        ["recMaking"] = new[] { "영상 만드는 중… 마메 창에서 게임이 빠르게 재생돼요. 끝나면 저절로 닫혀요.", "Making the video… MAME replays the game at full speed and closes by itself.", "動画作成中… MAMEが高速再生し、終わると自動で閉じます。", "Создаю видео… MAME прокрутит игру на полной скорости и закроется сам.", "Creando vídeo… MAME reproduce la partida a toda velocidad y se cierra solo.", "正在生成视频… MAME 会快速回放并自动关闭。", "Création… MAME rejoue la partie à pleine vitesse puis se ferme.", "Criando vídeo… o MAME reproduz em alta velocidade e fecha sozinho." },
        ["recMade"] = new[] { "영상을 만들었어요: {0}", "Video ready: {0}", "動画ができました: {0}", "Видео готово: {0}", "Vídeo listo: {0}", "视频已生成：{0}", "Vidéo prête : {0}", "Vídeo pronto: {0}" },
        ["recFail"] = new[] { "영상 만들기 실패 (코드 {0}). 녹화한 마메 버전과 같은지 확인해 주세요.", "Couldn't make the video (code {0}). Was it recorded with the same MAME version?", "動画作成に失敗（コード {0}）。同じMAMEバージョンで録画しましたか？", "Не удалось (код {0}). Запись сделана той же версией MAME?", "No se pudo (código {0}). ¿Se grabó con la misma versión de MAME?", "生成失败（代码 {0}）。是否用相同版本的 MAME 录制？", "Échec (code {0}). Enregistré avec la même version de MAME ?", "Falhou (código {0}). Foi gravado com a mesma versão do MAME?" },
        ["recNote"] = new[] { "녹화 파일은 같은 마메 버전에서만 재생돼요. 영상이 어긋나면 마메의 cfg·nvram 폴더에서 그 게임 파일을 지우고 다시 녹화해 보세요.", "Recordings only play back on the same MAME version. If the video goes out of sync, delete that game's files in MAME's cfg and nvram folders and record again.", "録画は同じMAMEバージョンでのみ再生できます。ずれる場合は cfg・nvram のそのゲームのファイルを消して録り直してください。", "Записи воспроизводятся только той же версией MAME. При рассинхроне удалите файлы игры в папках cfg и nvram и запишите заново.", "Solo se reproducen con la misma versión de MAME. Si se desincroniza, borra los archivos del juego en cfg y nvram y vuelve a grabar.", "录制只能用相同版本的 MAME 回放。若不同步，请删除 cfg、nvram 中该游戏的文件后重录。", "Les enregistrements ne se rejouent qu'avec la même version de MAME. En cas de décalage, supprimez les fichiers du jeu dans cfg et nvram puis réenregistrez.", "As gravações só reproduzem na mesma versão do MAME. Se dessincronizar, apague os arquivos do jogo em cfg e nvram e grave de novo." },
        ["recAsk"] = new[] { "이 녹화를 지울까요?\n{0}", "Delete this recording?\n{0}", "この録画を削除しますか？\n{0}", "Удалить эту запись?\n{0}", "¿Eliminar esta grabación?\n{0}", "删除此录制？\n{0}", "Supprimer cet enregistrement ?\n{0}", "Excluir esta gravação?\n{0}" },
        ["updateAvail"] = new[] { "새 버전 {0}이 나왔어요", "New version {0} is out", "新しいバージョン {0} が出ました", "Вышла новая версия {0}", "Hay una nueva versión {0}", "新版本 {0} 已发布", "Nouvelle version {0} disponible", "Nova versão {0} disponível" },
        ["updateGet"] = new[] { "받기", "Download", "ダウンロード", "Скачать", "Descargar", "下载", "Télécharger", "Baixar" },
        ["updateLater"] = new[] { "나중에", "Later", "あとで", "Позже", "Más tarde", "稍后", "Plus tard", "Depois" },
        ["updOn"] = new[] { "업데이트 알림: 켜짐", "Update notice: on", "更新通知: オン", "Уведомления об обновлении: вкл", "Aviso de actualización: sí", "更新提醒：开", "Avis de mise à jour : oui", "Aviso de atualização: ligado" },
        ["updOff"] = new[] { "업데이트 알림: 꺼짐", "Update notice: off", "更新通知: オフ", "Уведомления об обновлении: выкл", "Aviso de actualización: no", "更新提醒：关", "Avis de mise à jour : non", "Aviso de atualização: desligado" },
        ["colDate"] = new[] { "날짜", "Date", "日付", "Дата", "Fecha", "日期", "Date", "Data" },
        ["start"] = new[] { "게임 시작 (Enter)", "Start game (Enter)", "ゲーム開始 (Enter)", "Начать игру (Enter)", "Empezar (Enter)", "开始游戏 (Enter)", "Lancer le jeu (Entrée)", "Iniciar jogo (Enter)" },
    };

    static readonly Dictionary<string, int> Index = new()
    {
        ["ko"] = 0, ["en"] = 1, ["ja"] = 2, ["ru"] = 3, ["es"] = 4, ["zh"] = 5, ["fr"] = 6, ["pt"] = 7,
    };

    public static string Get(string lang, string key)
    {
        if (!T.TryGetValue(key, out var arr)) return key;
        int i = Index.TryGetValue(lang, out var n) ? n : 1;
        return arr[i];
    }

    public static string Format(string lang, string key, params object[] args)
    {
        try { return string.Format(System.Globalization.CultureInfo.InvariantCulture, Get(lang, key), args); }
        catch (FormatException) { return Get(lang, key); }
    }

    /// <summary>Used by the self-test: every key must have all 8 languages.</summary>
    public static IEnumerable<string> MissingTranslations()
    {
        foreach (var kv in T)
            if (kv.Value.Length != 8 || kv.Value.Any(string.IsNullOrWhiteSpace)) yield return kv.Key;
    }
}

/// <summary>Bindable text source for XAML: {Binding [key], Source={x:Static core:Loc.I}}.</summary>
public sealed class Loc : INotifyPropertyChanged
{
    public static Loc I { get; } = new();
    string _lang = "ko";

    public string Lang
    {
        get => _lang;
        set
        {
            _lang = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Item[]"));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Lang)));
        }
    }

    public string this[string key] => Strings.Get(_lang, key);
    public string F(string key, params object[] args) => Strings.Format(_lang, key, args);

    public event PropertyChangedEventHandler? PropertyChanged;
}
