// Interface languages, part 3: the "i" help card. Plain words, four short answers.
namespace HappKs {

public static partial class L {
    static void Info() {
        K("info_title", "Что это и зачем", "What this is for", "Що це і навіщо", "这是做什么的", "Para qué sirve", "Para que serve", "Wozu das Ganze",
          "À quoi ça sert", "A cosa serve", "Bu ne işe yarar", "Do czego to służy", "これは何のため", "무엇을 하나요", "Untuk apa ini", "Cái này để làm gì");
        K("info_body",
          "Что делает. Если VPN вдруг отключится, программа сразу закроет интернет. Так ваш настоящий IP и сайты, которые вы открываете, не будут видны провайдеру.\n\n" +
          "Зачем выбирать адрес. Когда защита включена, интернет без VPN закрыт полностью. Открытым остаётся только ваш VPN-сервер, чтобы Happ мог снова подключиться.\n\n" +
          "Что выбрать. Строку с подписью «VPN-сервер». Обычно она уже выбрана сама, ничего делать не нужно. Строки «сайт без VPN» — это сайты, которые Happ открывает напрямую. При включённой защите они работать не будут.\n\n" +
          "Сменили сервер в Happ? Выключите защиту, выберите новый адрес и включите снова. Окно потом можно закрыть: защита работает без него.",

          "What it does. If the VPN suddenly drops, the app closes the internet right away. Your real IP and the sites you open stay hidden from your provider.\n\n" +
          "Why pick an address. While protection is on, all internet outside the VPN is closed. Only your VPN server stays open, so Happ can reconnect.\n\n" +
          "What to pick. The line labelled “VPN server”. It is usually picked for you already. Lines labelled “site outside VPN” are sites Happ opens directly. They won’t work while protection is on.\n\n" +
          "Changed server in Happ? Turn protection off, pick the new address and turn it on again. You can then close the window: protection works without it.",

          "Що робить. Якщо VPN раптом відключиться, програма одразу закриє інтернет. Так ваш справжній IP і сайти, які ви відкриваєте, не побачить провайдер.\n\n" +
          "Навіщо обирати адресу. Коли захист увімкнено, інтернет без VPN закритий повністю. Відкритим лишається тільки ваш VPN-сервер, щоб Happ міг знову підключитися.\n\n" +
          "Що обрати. Рядок з підписом «VPN-сервер». Зазвичай він уже обраний сам. Рядки «сайт без VPN» — це сайти, які Happ відкриває напряму. З увімкненим захистом вони не працюватимуть.\n\n" +
          "Змінили сервер у Happ? Вимкніть захист, оберіть нову адресу й увімкніть знову. Потім вікно можна закрити: захист працює без нього.",

          "作用：VPN 一旦断开，本程序会立刻切断网络，这样运营商看不到你的真实 IP 和你访问的网站。\n\n" +
          "为什么要选地址：保护开启后，VPN 之外的网络全部关闭，只保留你的 VPN 服务器，让 Happ 能重新连接。\n\n" +
          "选哪个：选标注“VPN 服务器”的那一行，通常已经自动选好。标注“绕过 VPN 的网站”的是 Happ 直连的网站，保护开启后它们将无法使用。\n\n" +
          "在 Happ 里换了服务器？先关闭保护，选择新地址，再重新开启。之后可以关闭窗口，保护不依赖窗口运行。",

          "Qué hace. Si la VPN se cae de repente, el programa corta internet al instante. Así tu IP real y las webs que abres quedan ocultas para tu proveedor.\n\n" +
          "Por qué elegir una dirección. Con la protección activa, todo internet fuera de la VPN queda cerrado. Solo queda abierto tu servidor VPN, para que Happ pueda reconectarse.\n\n" +
          "Qué elegir. La línea marcada «servidor VPN». Normalmente ya está elegida. Las líneas «web sin VPN» son webs que Happ abre directamente; con la protección activa no funcionarán.\n\n" +
          "¿Cambiaste de servidor en Happ? Desactiva la protección, elige la nueva dirección y actívala otra vez. Luego puedes cerrar la ventana: la protección funciona sin ella.",

          "O que faz. Se a VPN cair de repente, o programa fecha a internet na hora. Assim seu IP real e os sites que você abre ficam ocultos do provedor.\n\n" +
          "Por que escolher um endereço. Com a proteção ativa, toda a internet fora da VPN fica fechada. Só o seu servidor VPN fica aberto, para o Happ conseguir reconectar.\n\n" +
          "O que escolher. A linha marcada “servidor VPN”. Normalmente já vem escolhida. As linhas “site sem VPN” são sites que o Happ abre diretamente; com a proteção ativa eles não funcionam.\n\n" +
          "Trocou de servidor no Happ? Desative a proteção, escolha o novo endereço e ative de novo. Depois pode fechar a janela: a proteção funciona sem ela.",

          "Was es tut. Fällt das VPN plötzlich aus, sperrt das Programm sofort das Internet. So bleiben Ihre echte IP und die besuchten Seiten vor dem Provider verborgen.\n\n" +
          "Warum eine Adresse wählen. Bei aktivem Schutz ist alles Internet außerhalb des VPN gesperrt. Offen bleibt nur Ihr VPN-Server, damit Happ neu verbinden kann.\n\n" +
          "Was wählen. Die Zeile „VPN-Server“. Meist ist sie schon gewählt. Zeilen „Seite ohne VPN“ sind Seiten, die Happ direkt öffnet; bei aktivem Schutz funktionieren sie nicht.\n\n" +
          "Server in Happ gewechselt? Schutz aus, neue Adresse wählen, wieder einschalten. Danach kann das Fenster zu: Der Schutz läuft ohne es.",

          "Ce que ça fait. Si le VPN tombe soudain, le programme coupe Internet aussitôt. Votre vraie IP et les sites ouverts restent cachés à votre fournisseur.\n\n" +
          "Pourquoi choisir une adresse. Protection active, tout Internet hors VPN est fermé. Seul votre serveur VPN reste ouvert, pour que Happ puisse se reconnecter.\n\n" +
          "Quoi choisir. La ligne « serveur VPN ». En général elle est déjà choisie. Les lignes « site hors VPN » sont des sites que Happ ouvre en direct ; protection active, ils ne marcheront pas.\n\n" +
          "Serveur changé dans Happ ? Désactivez, choisissez la nouvelle adresse, réactivez. Ensuite vous pouvez fermer la fenêtre : la protection marche sans elle.",

          "Cosa fa. Se la VPN cade all’improvviso, il programma chiude subito Internet. Così il tuo IP reale e i siti che apri restano nascosti al provider.\n\n" +
          "Perché scegliere un indirizzo. Con la protezione attiva, tutto Internet fuori dalla VPN è chiuso. Resta aperto solo il tuo server VPN, così Happ può riconnettersi.\n\n" +
          "Cosa scegliere. La riga “server VPN”. Di solito è già scelta. Le righe “sito senza VPN” sono siti che Happ apre direttamente; con la protezione attiva non funzioneranno.\n\n" +
          "Hai cambiato server in Happ? Disattiva, scegli il nuovo indirizzo e riattiva. Poi puoi chiudere la finestra: la protezione funziona senza.",

          "Ne yapar. VPN aniden koparsa program interneti hemen kapatır. Böylece gerçek IP’niz ve açtığınız siteler sağlayıcınızdan gizli kalır.\n\n" +
          "Neden adres seçiliyor. Koruma açıkken VPN dışındaki tüm internet kapalıdır. Happ yeniden bağlanabilsin diye yalnızca VPN sunucunuz açık kalır.\n\n" +
          "Ne seçmeli. “VPN sunucusu” yazan satırı. Genellikle zaten seçilidir. “VPN dışı site” satırları Happ’in doğrudan açtığı sitelerdir; koruma açıkken çalışmazlar.\n\n" +
          "Happ’te sunucu mu değişti? Korumayı kapatın, yeni adresi seçin, yeniden açın. Sonra pencereyi kapatabilirsiniz: koruma onsuz çalışır.",

          "Co robi. Jeśli VPN nagle padnie, program od razu odetnie internet. Twój prawdziwy IP i otwierane strony pozostaną ukryte przed dostawcą.\n\n" +
          "Po co wybierać adres. Przy włączonej ochronie cały internet poza VPN jest zamknięty. Otwarty zostaje tylko Twój serwer VPN, żeby Happ mógł się ponownie połączyć.\n\n" +
          "Co wybrać. Wiersz z podpisem „serwer VPN”. Zwykle jest już wybrany. Wiersze „strona bez VPN” to strony, które Happ otwiera bezpośrednio; przy ochronie nie będą działać.\n\n" +
          "Zmieniłeś serwer w Happ? Wyłącz ochronę, wybierz nowy adres i włącz ponownie. Potem okno można zamknąć: ochrona działa bez niego.",

          "何をするか：VPN が突然切れると、すぐにインターネットを止めます。本当の IP や開いているサイトがプロバイダーに見えなくなります。\n\n" +
          "アドレスを選ぶ理由：保護中は VPN 以外の通信がすべて止まります。Happ が再接続できるよう、あなたの VPN サーバーだけは開けておきます。\n\n" +
          "どれを選ぶか：「VPN サーバー」と書かれた行です。たいていは自動で選ばれています。「VPN 外のサイト」は Happ が直接開くサイトで、保護中は使えません。\n\n" +
          "Happ でサーバーを変えたら：保護をオフにし、新しいアドレスを選んで再びオンにします。その後ウィンドウは閉じてかまいません。",

          "하는 일: VPN이 갑자기 끊기면 프로그램이 즉시 인터넷을 막습니다. 실제 IP와 여는 사이트가 통신사에 노출되지 않습니다.\n\n" +
          "주소를 고르는 이유: 보호 중에는 VPN 밖의 인터넷이 모두 막힙니다. Happ가 다시 연결할 수 있도록 VPN 서버만 열어 둡니다.\n\n" +
          "무엇을 고를까: ‘VPN 서버’라고 적힌 줄입니다. 보통 이미 자동으로 선택되어 있습니다. ‘VPN 우회 사이트’ 줄은 Happ가 직접 여는 사이트로, 보호 중에는 열리지 않습니다.\n\n" +
          "Happ에서 서버를 바꿨다면: 보호를 끄고 새 주소를 고른 뒤 다시 켜세요. 그다음 창은 닫아도 됩니다.",

          "Apa fungsinya. Jika VPN tiba-tiba putus, program langsung menutup internet. IP asli dan situs yang Anda buka tetap tersembunyi dari penyedia.\n\n" +
          "Mengapa memilih alamat. Saat perlindungan aktif, semua internet di luar VPN ditutup. Hanya server VPN Anda yang tetap terbuka agar Happ bisa tersambung lagi.\n\n" +
          "Pilih yang mana. Baris bertuliskan “server VPN”. Biasanya sudah terpilih otomatis. Baris “situs tanpa VPN” adalah situs yang dibuka Happ langsung; saat perlindungan aktif situs itu tidak akan jalan.\n\n" +
          "Ganti server di Happ? Matikan perlindungan, pilih alamat baru, lalu aktifkan lagi. Setelah itu jendela boleh ditutup.",

          "Chức năng. Nếu VPN đột ngột ngắt, chương trình sẽ chặn Internet ngay. IP thật và các trang bạn mở sẽ không lộ với nhà mạng.\n\n" +
          "Vì sao phải chọn địa chỉ. Khi bảo vệ bật, mọi Internet ngoài VPN đều bị chặn. Chỉ máy chủ VPN của bạn được mở để Happ kết nối lại.\n\n" +
          "Chọn gì. Dòng ghi “máy chủ VPN”. Thường nó đã được chọn sẵn. Các dòng “trang ngoài VPN” là trang Happ mở trực tiếp; khi bảo vệ bật chúng sẽ không hoạt động.\n\n" +
          "Đổi máy chủ trong Happ? Tắt bảo vệ, chọn địa chỉ mới rồi bật lại. Sau đó có thể đóng cửa sổ.");
    }
}
}
