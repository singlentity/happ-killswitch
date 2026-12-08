// Interface languages, part 2: details, problems and errors.
namespace HappKs {

public static partial class L {
    static void Messages() {
        K("d_pick", "Не удалось точно понять, какой адрес — ваш VPN-сервер. Выберите его в списке ниже.",
          "Couldn’t tell for sure which address is your VPN server. Pick it in the list below.",
          "Не вдалося точно зрозуміти, яка адреса — ваш VPN-сервер. Оберіть її у списку нижче.",
          "无法确定哪个地址是你的 VPN 服务器，请在下方列表中选择。",
          "No se pudo saber con certeza qué dirección es tu servidor VPN. Elígela en la lista de abajo.",
          "Não foi possível saber ao certo qual endereço é o seu servidor VPN. Escolha-o na lista abaixo.",
          "Es ist nicht eindeutig, welche Adresse Ihr VPN-Server ist. Wählen Sie ihn unten in der Liste.",
          "Impossible de savoir avec certitude quelle adresse est votre serveur VPN. Choisissez-la dans la liste ci-dessous.",
          "Non è chiaro quale indirizzo sia il tuo server VPN. Sceglilo nell’elenco qui sotto.",
          "Hangi adresin VPN sunucunuz olduğu kesin anlaşılamadı. Aşağıdaki listeden seçin.",
          "Nie wiadomo na pewno, który adres to Twój serwer VPN. Wybierz go z listy poniżej.",
          "どのアドレスが VPN サーバーか判断できませんでした。下の一覧から選んでください。",
          "어느 주소가 VPN 서버인지 확실하지 않습니다. 아래 목록에서 고르세요.",
          "Tidak bisa dipastikan alamat mana server VPN Anda. Pilih di daftar di bawah.",
          "Không xác định chắc được địa chỉ nào là máy chủ VPN. Hãy chọn trong danh sách bên dưới.");
        K("w_notserver", "Через выбранный адрес почти нет трафика — это не VPN-сервер. Выберите в списке строку «VPN-сервер».",
          "The chosen address carries almost no traffic, so it isn’t the VPN server. Pick the “VPN server” line in the list.",
          "Через обрану адресу майже немає трафіку — це не VPN-сервер. Оберіть у списку рядок «VPN-сервер».",
          "所选地址几乎没有流量，它不是 VPN 服务器。请在列表中选择标为“VPN 服务器”的那一行。",
          "La dirección elegida casi no tiene tráfico: no es el servidor VPN. Elige la línea «servidor VPN» de la lista.",
          "O endereço escolhido quase não tem tráfego: não é o servidor VPN. Escolha a linha “servidor VPN” na lista.",
          "Über die gewählte Adresse läuft kaum Verkehr – das ist nicht der VPN-Server. Wählen Sie die Zeile „VPN-Server“.",
          "L’adresse choisie n’a presque pas de trafic : ce n’est pas le serveur VPN. Choisissez la ligne « serveur VPN ».",
          "L’indirizzo scelto non ha quasi traffico: non è il server VPN. Scegli la riga “server VPN”.",
          "Seçilen adreste neredeyse trafik yok, bu VPN sunucusu değil. Listeden “VPN sunucusu” satırını seçin.",
          "Przez wybrany adres prawie nie ma ruchu – to nie serwer VPN. Wybierz wiersz „serwer VPN”.",
          "選んだアドレスにはほとんど通信がなく、VPN サーバーではありません。一覧の「VPN サーバー」を選んでください。",
          "선택한 주소에는 트래픽이 거의 없어 VPN 서버가 아닙니다. 목록에서 ‘VPN 서버’ 줄을 고르세요.",
          "Alamat terpilih hampir tanpa lalu lintas, jadi bukan server VPN. Pilih baris “server VPN” di daftar.",
          "Địa chỉ đã chọn gần như không có lưu lượng nên không phải máy chủ VPN. Hãy chọn dòng “máy chủ VPN”.");
        K("item_server", "VPN-сервер", "VPN server", "VPN-сервер", "VPN 服务器", "servidor VPN", "servidor VPN", "VPN-Server", "serveur VPN",
          "server VPN", "VPN sunucusu", "serwer VPN", "VPN サーバー", "VPN 서버", "server VPN", "máy chủ VPN");
        K("item_site", "сайт без VPN", "site outside VPN", "сайт без VPN", "绕过 VPN 的网站", "web sin VPN", "site sem VPN", "Seite ohne VPN",
          "site hors VPN", "sito senza VPN", "VPN dışı site", "strona bez VPN", "VPN 外のサイト", "VPN 우회 사이트", "situs tanpa VPN", "trang ngoài VPN");
        K("upd_banner", "Вышла версия {0} — скачать", "Version {0} is out — download", "Вийшла версія {0} — завантажити", "新版本 {0} 已发布 — 下载",
          "Ya está la versión {0} — descargar", "Saiu a versão {0} — baixar", "Version {0} ist da — herunterladen", "La version {0} est sortie — télécharger",
          "È uscita la versione {0} — scarica", "{0} sürümü çıktı — indir", "Wyszła wersja {0} — pobierz", "バージョン {0} 公開 — ダウンロード",
          "버전 {0} 출시 — 다운로드", "Versi {0} sudah rilis — unduh", "Đã có phiên bản {0} — tải về");
        K("item_conns", "{0} подключ.", "{0} conn.", "{0} з’єдн.", "{0} 个连接", "{0} conex.", "{0} conex.", "{0} Verb.", "{0} connex.", "{0} conn.",
          "{0} bağl.", "{0} poł.", "接続 {0}", "연결 {0}", "{0} kon.", "{0} kết nối");
        K("d_takeover", "Новая защита встанет поверх старой, потом старая будет удалена. Связь не прерывается.",
          "The new protection goes on top of the old one, then the old one is removed. The connection stays up.",
          "Новий захист стане поверх старого, потім старий буде видалено. Зв’язок не переривається.",
          "新保护会先叠加在旧保护之上，然后删除旧保护。连接不会中断。",
          "La nueva protección se coloca sobre la antigua y luego se quita la antigua. La conexión no se corta.",
          "A nova proteção entra por cima da antiga e depois a antiga é removida. A conexão não cai.",
          "Der neue Schutz legt sich über den alten, danach wird der alte entfernt. Die Verbindung bleibt bestehen.",
          "La nouvelle protection se pose sur l’ancienne, puis l’ancienne est retirée. La connexion n’est pas coupée.",
          "La nuova protezione si sovrappone alla vecchia, poi la vecchia viene rimossa. La connessione non si interrompe.",
          "Yeni koruma eskisinin üstüne kurulur, sonra eskisi kaldırılır. Bağlantı kesilmez.",
          "Nowa ochrona stanie na starej, potem stara zostanie usunięta. Połączenie nie zostanie przerwane.",
          "新しい保護を古い保護の上に重ね、その後で古いものを削除します。接続は切れません。",
          "새 보호를 이전 보호 위에 먼저 적용한 뒤 이전 것을 제거합니다. 연결은 끊기지 않습니다.",
          "Perlindungan baru dipasang di atas yang lama, lalu yang lama dihapus. Koneksi tidak terputus.",
          "Bảo vệ mới được đặt lên trên bản cũ, sau đó bản cũ bị gỡ. Kết nối không bị gián đoạn.");
        K("d_rules", "Правила хранит брандмауэр системы. Программа в фоне не работает.",
          "The system firewall keeps the rules. Nothing runs in the background.",
          "Правила зберігає брандмауер системи. Програма у фоні не працює.",
          "规则由系统防火墙保存，本程序不会在后台运行。",
          "Las reglas las guarda el firewall del sistema. Nada queda en segundo plano.",
          "As regras ficam no firewall do sistema. Nada fica rodando em segundo plano.",
          "Die Regeln hält die System-Firewall. Im Hintergrund läuft nichts.",
          "Le pare-feu du système conserve les règles. Rien ne tourne en arrière-plan.",
          "Le regole le conserva il firewall di sistema. Nulla resta in background.",
          "Kuralları sistem güvenlik duvarı tutar. Arka planda hiçbir şey çalışmaz.",
          "Reguły przechowuje zapora systemu. Nic nie działa w tle.",
          "ルールはシステムのファイアウォールが保持します。バックグラウンドでは何も動きません。",
          "규칙은 시스템 방화벽이 보관합니다. 백그라운드에서 실행되는 것은 없습니다.",
          "Aturan disimpan oleh firewall sistem. Tidak ada yang berjalan di latar belakang.",
          "Tường lửa hệ thống giữ các quy tắc. Không có gì chạy nền.");
        K("d_cantdetect", "Не удалось понять, как работает Happ: {0}.", "Can’t tell how Happ is working: {0}.", "Не вдалося зрозуміти, як працює Happ: {0}.",
          "无法确定 Happ 的工作方式：{0}。", "No se pudo saber cómo funciona Happ: {0}.", "Não foi possível saber como o Happ funciona: {0}.",
          "Unklar, wie Happ arbeitet: {0}.", "Impossible de savoir comment Happ fonctionne : {0}.", "Impossibile capire come funziona Happ: {0}.",
          "Happ’in nasıl çalıştığı anlaşılamadı: {0}.", "Nie wiadomo, jak działa Happ: {0}.", "Happ の動作方式が分かりません：{0}。",
          "Happ의 작동 방식을 알 수 없습니다: {0}.", "Tidak bisa mengetahui cara kerja Happ: {0}.", "Không xác định được cách Happ hoạt động: {0}.");
        K("m_notrunning", "Happ не запущен", "Happ is not running", "Happ не запущено", "Happ 未运行", "Happ no está abierto", "o Happ não está aberto",
          "Happ läuft nicht", "Happ n’est pas lancé", "Happ non è avviato", "Happ çalışmıyor", "Happ nie jest uruchomiony", "Happ が起動していません",
          "Happ가 실행되지 않음", "Happ tidak berjalan", "Happ chưa chạy");
        K("m_hint_missing", "адаптер «{0}» из настроек не найден", "adapter “{0}” from settings not found", "адаптер «{0}» з налаштувань не знайдено",
          "未找到设置中的网卡“{0}”", "no se encontró el adaptador “{0}” de la configuración", "adaptador “{0}” das configurações não encontrado",
          "Adapter „{0}“ aus den Einstellungen nicht gefunden", "adaptateur « {0} » des réglages introuvable", "adattatore “{0}” delle impostazioni non trovato",
          "ayarlardaki “{0}” bağdaştırıcısı bulunamadı", "nie znaleziono karty „{0}” z ustawień", "設定のアダプター「{0}」が見つかりません",
          "설정의 어댑터 “{0}”을(를) 찾을 수 없음", "adaptor “{0}” dari pengaturan tidak ditemukan", "không tìm thấy bộ điều hợp “{0}” trong cài đặt");
        K("m_hint_notbest", "интернет сейчас идёт не через «{0}»", "internet is not going through “{0}” now", "інтернет зараз іде не через «{0}»",
          "当前网络没有经过“{0}”", "internet no pasa ahora por “{0}”", "a internet não está passando por “{0}”", "Internet läuft gerade nicht über „{0}“",
          "Internet ne passe pas par « {0} » en ce moment", "Internet ora non passa da “{0}”", "internet şu an “{0}” üzerinden gitmiyor",
          "internet nie idzie teraz przez „{0}”", "現在インターネットは「{0}」を通っていません", "현재 인터넷이 “{0}”을(를) 거치지 않음",
          "internet saat ini tidak lewat “{0}”", "Internet hiện không đi qua “{0}”");
        K("n_v6", "IPv6 идёт мимо туннеля — будет заблокирован", "IPv6 bypasses the tunnel and will be blocked", "IPv6 іде повз тунель — буде заблоковано",
          "IPv6 绕过了隧道，将被阻断", "IPv6 evita el túnel y será bloqueado", "o IPv6 passa fora do túnel e será bloqueado",
          "IPv6 läuft am Tunnel vorbei und wird gesperrt", "l’IPv6 contourne le tunnel et sera bloqué", "l’IPv6 aggira il tunnel e verrà bloccato",
          "IPv6 tüneli atlıyor, engellenecek", "IPv6 omija tunel i zostanie zablokowane", "IPv6 はトンネルを通らないため遮断されます",
          "IPv6가 터널을 우회하므로 차단됩니다", "IPv6 melewati terowongan dan akan diblokir", "IPv6 đi vòng qua đường hầm và sẽ bị chặn");
        K("n_proxy_too", "системный прокси тоже включён, но TUN всё равно покрывает весь трафик", "system proxy is on too, but TUN covers all traffic anyway",
          "системний проксі теж увімкнено, але TUN усе одно покриває весь трафік", "系统代理也已开启，但 TUN 仍覆盖全部流量",
          "el proxy del sistema también está activo, pero TUN cubre todo el tráfico", "o proxy do sistema também está ativo, mas o TUN cobre todo o tráfego",
          "System-Proxy ist auch an, TUN deckt aber ohnehin allen Verkehr ab", "le proxy système est aussi actif, mais le TUN couvre tout le trafic",
          "anche il proxy di sistema è attivo, ma TUN copre comunque tutto il traffico", "sistem proxy’si de açık ama TUN zaten tüm trafiği kapsıyor",
          "proxy systemowe też jest włączone, ale TUN i tak obejmuje cały ruch", "システム プロキシもオンですが、TUN がすべての通信をカバーします",
          "시스템 프록시도 켜져 있지만 TUN이 모든 트래픽을 처리합니다", "proxy sistem juga aktif, tetapi TUN tetap mencakup semua lalu lintas",
          "proxy hệ thống cũng bật, nhưng TUN vẫn bao toàn bộ lưu lượng");
        K("n_proxy", "режим прокси: программы без поддержки прокси останутся без интернета", "proxy mode: apps that ignore the proxy will have no internet",
          "режим проксі: програми без підтримки проксі залишаться без інтернету", "代理模式：不支持代理的程序将无法上网",
          "modo proxy: las apps sin soporte de proxy se quedarán sin internet", "modo proxy: apps sem suporte a proxy ficarão sem internet",
          "Proxy-Modus: Programme ohne Proxy-Unterstützung haben kein Internet", "mode proxy : les applis sans proxy n’auront pas Internet",
          "modalità proxy: le app senza proxy resteranno senza Internet", "proxy modu: proxy desteklemeyen uygulamalar internetsiz kalır",
          "tryb proxy: programy bez obsługi proxy zostaną bez internetu", "プロキシ モード：プロキシ非対応のアプリは通信できなくなります",
          "프록시 모드: 프록시를 지원하지 않는 앱은 인터넷이 끊깁니다", "mode proxy: aplikasi tanpa dukungan proxy tidak akan dapat internet",
          "chế độ proxy: ứng dụng không hỗ trợ proxy sẽ mất Internet");
        K("m_noroute", "система не сообщила, через какой адаптер идёт интернет", "the system did not report which adapter carries internet traffic",
          "система не повідомила, через який адаптер іде інтернет", "系统未报告网络经过哪个网卡", "el sistema no indicó por qué adaptador sale internet",
          "o sistema não informou por qual adaptador passa a internet", "das System meldet nicht, über welchen Adapter das Internet läuft",
          "le système n’indique pas par quel adaptateur passe Internet", "il sistema non indica da quale adattatore passa Internet",
          "sistem internetin hangi bağdaştırıcıdan gittiğini bildirmedi", "system nie podał, przez którą kartę idzie internet",
          "インターネットがどのアダプターを通るかシステムが返しませんでした", "시스템이 인터넷이 어느 어댑터로 나가는지 알려 주지 않았습니다",
          "sistem tidak memberi tahu adaptor mana yang dipakai internet", "hệ thống không cho biết Internet đi qua bộ điều hợp nào");
        K("m_direct", "интернет идёт напрямую через «{0}», а TUN и прокси Happ не включены", "internet goes directly through “{0}”; Happ’s TUN and proxy are off",
          "інтернет іде напряму через «{0}», а TUN і проксі Happ не ввімкнено", "网络直接经过“{0}”，Happ 的 TUN 和代理都未开启",
          "internet sale directo por “{0}” y el TUN y el proxy de Happ están apagados", "a internet sai direto por “{0}” e o TUN e o proxy do Happ estão desligados",
          "Internet läuft direkt über „{0}“, TUN und Proxy von Happ sind aus", "Internet passe en direct par « {0} », le TUN et le proxy de Happ sont coupés",
          "Internet passa direttamente da “{0}”, TUN e proxy di Happ sono spenti", "internet doğrudan “{0}” üzerinden gidiyor, Happ’in TUN ve proxy’si kapalı",
          "internet idzie bezpośrednio przez „{0}”, a TUN i proxy Happ są wyłączone", "インターネットは「{0}」から直接出ており、Happ の TUN もプロキシもオフです",
          "인터넷이 “{0}”(으)로 직접 나가며 Happ의 TUN과 프록시가 꺼져 있습니다", "internet langsung lewat “{0}”, TUN dan proxy Happ mati",
          "Internet đi thẳng qua “{0}”, TUN và proxy của Happ đều tắt");
        K("e_noconn", "Happ сейчас не соединён с сервером. Подключите VPN.", "Happ is not connected to a server. Connect the VPN.",
          "Happ зараз не з’єднаний із сервером. Підключіть VPN.", "Happ 当前未连接服务器，请先连接 VPN。", "Happ no está conectado a un servidor. Conecta la VPN.",
          "O Happ não está conectado a um servidor. Conecte a VPN.", "Happ ist mit keinem Server verbunden. Verbinden Sie das VPN.",
          "Happ n’est connecté à aucun serveur. Connectez le VPN.", "Happ non è connesso a un server. Connetti la VPN.",
          "Happ bir sunucuya bağlı değil. VPN’i bağlayın.", "Happ nie jest połączony z serwerem. Połącz VPN.", "Happ はサーバーに接続されていません。VPN を接続してください。",
          "Happ가 서버에 연결되어 있지 않습니다. VPN을 연결하세요.", "Happ belum terhubung ke server. Sambungkan VPN.", "Happ chưa kết nối máy chủ. Hãy bật VPN.");
        K("e_nocore", "Не найдено ядро Happ (xray / sing-box).", "Happ’s core (xray / sing-box) was not found.", "Не знайдено ядро Happ (xray / sing-box).",
          "未找到 Happ 内核（xray / sing-box）。", "No se encontró el núcleo de Happ (xray / sing-box).", "Núcleo do Happ (xray / sing-box) não encontrado.",
          "Happ-Kern (xray / sing-box) nicht gefunden.", "Cœur de Happ (xray / sing-box) introuvable.", "Core di Happ (xray / sing-box) non trovato.",
          "Happ çekirdeği (xray / sing-box) bulunamadı.", "Nie znaleziono rdzenia Happ (xray / sing-box).", "Happ のコア (xray / sing-box) が見つかりません。",
          "Happ 코어(xray / sing-box)를 찾을 수 없습니다.", "Inti Happ (xray / sing-box) tidak ditemukan.", "Không tìm thấy lõi Happ (xray / sing-box).");
        K("e_noserver", "Нет адреса VPN-сервера.", "No VPN server address.", "Немає адреси VPN-сервера.", "没有 VPN 服务器地址。", "No hay dirección del servidor VPN.",
          "Sem endereço do servidor VPN.", "Keine VPN-Serveradresse.", "Aucune adresse de serveur VPN.", "Nessun indirizzo del server VPN.",
          "VPN sunucu adresi yok.", "Brak adresu serwera VPN.", "VPN サーバーのアドレスがありません。", "VPN 서버 주소가 없습니다.", "Tidak ada alamat server VPN.",
          "Không có địa chỉ máy chủ VPN.");
        K("p_nojournal", "правила есть, журнала нет: нажмите «Выключить»", "rules exist but the journal is missing: press “Turn off”",
          "правила є, журналу немає: натисніть «Вимкнути»", "规则存在但日志缺失：请点击“关闭”", "hay reglas pero falta el registro: pulsa “Desactivar”",
          "há regras mas falta o registro: toque em “Desativar”", "Regeln vorhanden, Journal fehlt: „Ausschalten“ drücken", "règles présentes sans journal : appuyez sur « Désactiver »",
          "regole presenti senza registro: premi “Disattiva”", "kurallar var ama kayıt yok: “Kapat”a basın", "reguły są, dziennika brak: naciśnij „Wyłącz”",
          "ルールはあるが記録がありません：「オフにする」を押してください", "규칙은 있으나 기록이 없습니다: ‘끄기’를 누르세요", "aturan ada tetapi catatan hilang: tekan “Matikan”",
          "có quy tắc nhưng thiếu nhật ký: hãy bấm “Tắt”");
        K("p_removed", "правила защиты удалены", "protection rules were removed", "правила захисту видалено", "保护规则已被删除", "se eliminaron las reglas",
          "as regras foram removidas", "Schutzregeln wurden gelöscht", "les règles ont été supprimées", "le regole sono state eliminate", "koruma kuralları silindi",
          "reguły ochrony usunięto", "保護ルールが削除されました", "보호 규칙이 삭제됨", "aturan perlindungan terhapus", "quy tắc bảo vệ đã bị xóa");
        K("p_disabled", "часть правил выключена", "some rules are disabled", "частину правил вимкнено", "部分规则已被禁用", "algunas reglas están desactivadas",
          "algumas regras estão desativadas", "einige Regeln sind deaktiviert", "certaines règles sont désactivées", "alcune regole sono disattivate",
          "bazı kurallar kapalı", "część reguł jest wyłączona", "一部のルールが無効です", "일부 규칙이 꺼져 있음", "sebagian aturan nonaktif", "một số quy tắc bị tắt");
        K("p_profiles", "блокировка снята в профилях: {0}", "blocking was lifted in profiles: {0}", "блокування знято в профілях: {0}", "以下配置文件已取消阻断：{0}",
          "se quitó el bloqueo en los perfiles: {0}", "o bloqueio foi retirado nos perfis: {0}", "Sperre aufgehoben in Profilen: {0}", "blocage levé dans les profils : {0}",
          "blocco rimosso nei profili: {0}", "şu profillerde engel kaldırıldı: {0}", "blokadę zdjęto w profilach: {0}", "次のプロファイルで遮断が解除：{0}",
          "다음 프로필에서 차단 해제됨: {0}", "pemblokiran dicabut di profil: {0}", "đã gỡ chặn ở các hồ sơ: {0}");
        K("p_leak", "появилось разрешающее правило: {0}", "a new allow rule appeared: {0}", "з’явилося дозвільне правило: {0}", "出现了新的放行规则：{0}",
          "apareció una regla que permite tráfico: {0}", "surgiu uma regra de permissão: {0}", "neue Zulassungsregel: {0}", "une règle d’autorisation est apparue : {0}",
          "è comparsa una regola di consenso: {0}", "yeni bir izin kuralı çıktı: {0}", "pojawiła się reguła zezwalająca: {0}", "許可ルールが追加されました：{0}",
          "허용 규칙이 새로 생김: {0}", "muncul aturan izin baru: {0}", "xuất hiện quy tắc cho phép: {0}");
        K("p_newguid", "Happ пересоздал адаптер: нажмите «Обновить правила»", "Happ recreated its adapter: press “Update rules”",
          "Happ перестворив адаптер: натисніть «Оновити правила»", "Happ 重建了网卡：请点击“更新规则”", "Happ recreó su adaptador: pulsa “Actualizar reglas”",
          "o Happ recriou o adaptador: toque em “Atualizar regras”", "Happ hat den Adapter neu erstellt: „Regeln erneuern“ drücken",
          "Happ a recréé son adaptateur : appuyez sur « Mettre à jour »", "Happ ha ricreato l’adattatore: premi “Aggiorna regole”",
          "Happ bağdaştırıcıyı yeniden oluşturdu: “Kuralları güncelle”ye basın", "Happ utworzył kartę na nowo: naciśnij „Odśwież reguły”",
          "Happ がアダプターを作り直しました：「ルールを更新」を押してください", "Happ가 어댑터를 다시 만들었습니다: ‘규칙 업데이트’를 누르세요",
          "Happ membuat ulang adaptornya: tekan “Perbarui aturan”", "Happ đã tạo lại bộ điều hợp: hãy bấm “Cập nhật quy tắc”");
        K("e_invalid", "Недопустимые данные: {0}", "Invalid data: {0}", "Неприпустимі дані: {0}", "数据无效：{0}", "Datos no válidos: {0}", "Dados inválidos: {0}",
          "Ungültige Daten: {0}", "Données non valides : {0}", "Dati non validi: {0}", "Geçersiz veri: {0}", "Nieprawidłowe dane: {0}", "無効なデータ：{0}",
          "잘못된 데이터: {0}", "Data tidak valid: {0}", "Dữ liệu không hợp lệ: {0}");
        K("e_nothing", "Нечего включать.", "Nothing to turn on.", "Нічого вмикати.", "没有可开启的内容。", "No hay nada que activar.", "Nada para ativar.",
          "Nichts zum Einschalten.", "Rien à activer.", "Niente da attivare.", "Açılacak bir şey yok.", "Nie ma czego włączyć.", "オンにする対象がありません。",
          "켤 대상이 없습니다.", "Tidak ada yang bisa diaktifkan.", "Không có gì để bật.");
        K("e_notconfirmed", "Система не подтвердила действие.", "The system did not confirm the action.", "Система не підтвердила дію.", "系统未确认该操作。",
          "El sistema no confirmó la acción.", "O sistema não confirmou a ação.", "Das System hat die Aktion nicht bestätigt.", "Le système n’a pas confirmé l’action.",
          "Il sistema non ha confermato l’azione.", "Sistem işlemi onaylamadı.", "System nie potwierdził działania.", "システムが操作を確認しませんでした。",
          "시스템이 작업을 확인하지 않았습니다.", "Sistem tidak mengonfirmasi tindakan.", "Hệ thống không xác nhận thao tác.");
        K("e_timeout", "Система не ответила за 5 минут.", "The system did not answer within 5 minutes.", "Система не відповіла за 5 хвилин.", "系统 5 分钟内没有响应。",
          "El sistema no respondió en 5 minutos.", "O sistema não respondeu em 5 minutos.", "Das System hat 5 Minuten nicht geantwortet.",
          "Le système n’a pas répondu en 5 minutes.", "Il sistema non ha risposto entro 5 minuti.", "Sistem 5 dakika içinde yanıt vermedi.",
          "System nie odpowiedział w ciągu 5 minut.", "システムが 5 分以内に応答しませんでした。", "시스템이 5분 안에 응답하지 않았습니다.",
          "Sistem tidak menjawab dalam 5 menit.", "Hệ thống không phản hồi trong 5 phút.");
        K("e_rollback", "Не включилось, всё возвращено как было.", "Did not turn on; everything was put back as it was.", "Не ввімкнулося, усе повернуто як було.",
          "未能开启，一切已恢复原样。", "No se activó; todo volvió a como estaba.", "Não ativou; tudo voltou ao que era.", "Nicht eingeschaltet, alles wurde zurückgesetzt.",
          "Activation échouée, tout a été remis comme avant.", "Non attivato, tutto è tornato com’era.", "Açılmadı, her şey eski haline döndü.",
          "Nie włączyło się, wszystko przywrócono.", "オンにできず、すべて元に戻しました。", "켜지지 않아 모두 원래대로 되돌렸습니다.",
          "Gagal aktif, semua dikembalikan seperti semula.", "Không bật được, mọi thứ đã được trả về như cũ.");
        K("e_unknown_action", "Неизвестное действие.", "Unknown action.", "Невідома дія.", "未知操作。", "Acción desconocida.", "Ação desconhecida.", "Unbekannte Aktion.",
          "Action inconnue.", "Azione sconosciuta.", "Bilinmeyen işlem.", "Nieznane działanie.", "不明な操作です。", "알 수 없는 작업입니다.", "Tindakan tidak dikenal.", "Thao tác không xác định.");
        K("e_nopkexec", "Нет pkexec. Выполните в терминале: {0}", "pkexec not found. Run in a terminal: {0}", "Немає pkexec. Виконайте в терміналі: {0}",
          "未找到 pkexec。请在终端运行：{0}", "Falta pkexec. Ejecuta en una terminal: {0}", "pkexec ausente. Execute no terminal: {0}", "pkexec fehlt. Im Terminal ausführen: {0}",
          "pkexec introuvable. Exécutez dans un terminal : {0}", "pkexec mancante. Esegui nel terminale: {0}", "pkexec yok. Terminalde çalıştırın: {0}",
          "Brak pkexec. Uruchom w terminalu: {0}", "pkexec がありません。ターミナルで実行してください：{0}", "pkexec이 없습니다. 터미널에서 실행하세요: {0}",
          "pkexec tidak ada. Jalankan di terminal: {0}", "Không có pkexec. Hãy chạy trong terminal: {0}");
        K("e_nonft", "Не найден nftables (nft). Установите пакет nftables.", "nftables (nft) not found. Install the nftables package.",
          "Не знайдено nftables (nft). Установіть пакет nftables.", "未找到 nftables (nft)，请安装 nftables 软件包。", "No se encontró nftables (nft). Instala el paquete nftables.",
          "nftables (nft) não encontrado. Instale o pacote nftables.", "nftables (nft) fehlt. Paket nftables installieren.", "nftables (nft) introuvable. Installez le paquet nftables.",
          "nftables (nft) non trovato. Installa il pacchetto nftables.", "nftables (nft) bulunamadı. nftables paketini kurun.", "Brak nftables (nft). Zainstaluj pakiet nftables.",
          "nftables (nft) が見つかりません。nftables パッケージを入れてください。", "nftables(nft)가 없습니다. nftables 패키지를 설치하세요.",
          "nftables (nft) tidak ditemukan. Pasang paket nftables.", "Không tìm thấy nftables (nft). Hãy cài gói nftables.");
        K("e_noprog", "Не найдена программа {0}", "Program not found: {0}", "Не знайдено програму {0}", "未找到程序 {0}", "No se encontró el programa {0}",
          "Programa não encontrado: {0}", "Programm nicht gefunden: {0}", "Programme introuvable : {0}", "Programma non trovato: {0}", "Program bulunamadı: {0}",
          "Nie znaleziono programu {0}", "プログラムが見つかりません：{0}", "프로그램을 찾을 수 없음: {0}", "Program tidak ditemukan: {0}", "Không tìm thấy chương trình {0}");
        K("e_noanswer", "{0}: нет ответа", "{0}: no answer", "{0}: немає відповіді", "{0}：无响应", "{0}: sin respuesta", "{0}: sem resposta", "{0}: keine Antwort",
          "{0} : pas de réponse", "{0}: nessuna risposta", "{0}: yanıt yok", "{0}: brak odpowiedzi", "{0}：応答なし", "{0}: 응답 없음", "{0}: tidak ada jawaban", "{0}: không phản hồi");
        K("e_needroot", "Нужны права администратора.", "Administrator rights are required.", "Потрібні права адміністратора.", "需要管理员权限。",
          "Se necesitan permisos de administrador.", "São necessárias permissões de administrador.", "Administratorrechte erforderlich.", "Droits administrateur requis.",
          "Servono i permessi di amministratore.", "Yönetici izni gerekiyor.", "Wymagane uprawnienia administratora.", "管理者権限が必要です。", "관리자 권한이 필요합니다.",
          "Perlu hak administrator.", "Cần quyền quản trị.");
    }
}
}
