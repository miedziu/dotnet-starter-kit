export function AboutPage() {
  return (
    <div className="mx-auto w-full max-w-3xl px-4 py-12 md:px-6">
      <article>
        <p className="text-[11.5px] font-semibold uppercase tracking-[0.18em] text-[var(--color-muted-foreground)]">
          1Polska
        </p>
        <h1 className="mt-3 font-display text-3xl font-semibold tracking-tight md:text-4xl">
          Lista Społeczna
        </h1>
        <h2 className="mt-8 font-display text-2xl font-semibold tracking-tight">
          Definicja i zasady „gry”
        </h2>
        <p className="mt-3 text-[15px] leading-relaxed">
          (Uwaga formalna: każda ogólnokrajowa lista wyborcza składa się z 41 list okręgowych i
          zawiera od 460 do 920 nazwisk kandydatów).
        </p>

        <ol className="mt-6 list-decimal space-y-4 pl-6 text-[15px] leading-relaxed marker:text-[var(--color-muted-foreground)]">
          <li>
            Lista Społeczna to lista wyborcza umożliwiająca kandydatom{" "}
            <strong>samodzielny i niezależny start w wyborach do sejmu, na równych dla wszystkich
            zasadach</strong>, w ramach jednej wspólnej listy (jednego komitetu wyborczego).
          </li>
          <li>
            <p>
              Każdy wyborca ma prawo ubiegać się na równych zasadach o miejsce na Liście Społecznej
              (czyli zgłosić chęć / gotowość reprezentowania społeczeństwa w sejmie) i nikt nie może
              odgórnie go tego prawa pozbawić. (Osoba korzystająca z tego prawa to „Reprezentant”).
            </p>
            <p className="mt-2">
              <strong>2a.</strong> Reprezentant może pozbawić się tego prawa sam{" "}
              <strong>(wykluczyć się z Listy Społecznej) — jeśli zostanie przyłapany na celowym
              kłamstwie lub zatajeniu prawdy</strong> odnośnie swojej przeszłości (w tym politycznej),
              życiorysu, prawdziwych poglądów czy planowanych działań jako ewentualny poseł (kontrakt
              wyborczy).{" "}
              <strong>UCZCIWOŚĆ (prawdomówność) wobec wyborców jest najważniejszą kompetencją i
              kategorią.</strong>
            </p>
          </li>
          <li>
            <strong>To wyborcy w dniu głosowania (w dniu wyborów powszechnych) mają wybrać
            najlepszych kandydatów startujących samodzielnie</strong> w ramach Listy Społecznej — i
            posłami zostaną ci, którzy zdobędą największą liczbę głosów (wg przydziału mandatów dla
            Listy Społecznej przez PKW).
          </li>
          <li>
            <p>
              Rolą Komitetu Wyborczego wystawiającego Listę Społeczną jest możliwie jak najuczciwsze
              zaprezentowanie wyborcom wszystkich kandydatów, na równych zasadach, oraz promowanie
              „wybierania posłów bezpośrednio spośród niezależnych kandydatów” zamiast „wybierania
              pomiędzy partiami”. (Lista Społeczna oferuje „autentyczny wybór” zamiast „partyjnego,
              fałszywego politycznego PR-u”).
            </p>
            <p className="mt-2">
              <strong>4a.</strong> W szczególności Lista Społeczna nie może promować tylko
              pojedynczych twarzy (np. tzw. „jedynek”) tak jak wszystkie inne partie — wszystkie
              działania w kampanii mają ODRÓŻNIAĆ Listę Społeczną od innych partii i ich metod
              działania, bo ta faktyczna RÓŻNICA jakości jest jej siłą i kluczową cechą.
            </p>
          </li>
        </ol>

        <h3 className="mt-8 font-display text-xl font-semibold tracking-tight">
          Układanie list wyborczych
        </h3>
        <ol
          className="mt-4 list-decimal space-y-4 pl-6 text-[15px] leading-relaxed marker:text-[var(--color-muted-foreground)]"
          start={5}
        >
          <li>
            Ponieważ formalnym wymogiem kodeksu wyborczego są numerowane listy wyborcze o
            ograniczonej liczbie kandydatów oraz z parytetem płci — Lista Społeczna też musi ten
            wymóg spełniać, stąd konieczność tzw. „ułożenia list okręgowych” przed ich rejestracją.
          </li>
          <li>
            <strong>Główną zasadą Listy Społecznej jest to, że okręgowe listy wyborcze</strong>{" "}
            (tworzące Listę Społeczną){" "}
            <strong>powstają ODDOLNIE, NIEZALEŻNIE i SUWERENNIE w każdym z okręgów wyborczych —
            poprzez JAWNE (w tym rejestrowane kamerą) PRAWYBORY.</strong> (Nie ma żadnego centralnego
            komitetu, który mianuje „jedynki”).
          </li>
          <li>
            <p>
              Okręgowe listy wyborcze ułożą sami wyborcy danego okręgu, którzy zaangażują się w
              powstanie i rejestrację Listy Społecznej — a więc głównie Reprezentanci oraz członkowie
              sztabów okręgowych zbierających podpisy i formalnie rejestrujących listy w OKW.
            </p>
            <p className="mt-2">
              <strong>7a.</strong> Czas od teraz do ostatecznych spotkań w okręgach, na których
              odbędą się JAWNE PRAWYBORY — to czas na poznanie i zaprezentowanie się reprezentantów,
              na „sprawdzenie się w boju” (wspólną pracę i zbieranie podpisów) oraz na weryfikację /
              konfrontację reprezentantów.
            </p>
          </li>
          <li>
            <p>
              PRAWYBORY (ułożenie kandydatów w kolejności na listach wyborczych) odbędą się poprzez
              jawne głosowanie osób określonych w pkt 7 metodą zaprezentowaną na warsztatach
              1Polska — każdy głosujący układa kandydatów w kolejności (od najlepszego do najmniej
              odpowiedniego).
            </p>
            <p className="mt-2">
              <strong>8a.</strong> Głosy są sumowane (miejsce na liście każdego głosującego to
              punkty; im mniej punktów, tym więcej razy kandydat był na wyższym miejscu) i kandydaci
              są sortowani rosnąco wg sumy punktów (im mniej punktów, tym lepiej, tym wyższe miejsce
              w rankingu).
            </p>
            <p className="mt-2">
              <strong>8b. Okręgowa lista wyborcza powstaje na podstawie rankingu w następujący
              sposób:</strong>
            </p>
            <ul className="mt-2 list-disc space-y-1 pl-6">
              <li>
                pierwszeństwo mają kandydaci, którzy podpisali KONTRAKT WYBORCZY — układa się ich na
                górze listy, wg kolejności w rankingu;
              </li>
              <li>
                jeśli nadal są wolne miejsca, uzupełnia się je pozostałymi kandydatami, wg kolejności
                w rankingu;
              </li>
              <li>
                na koniec trzeba uwzględnić formalny wymóg parytetu płci: idąc od dołu listy,
                wymienić „panów na panie” (lub na odwrót), uzupełniając listę osobami brakującej
                płci wg rankingu.
              </li>
            </ul>
          </li>
          <li>
            KONTRAKT WYBORCZY to indywidualne (spersonalizowane) zobowiązanie kandydata na piśmie, w
            którym kandydat określa, w jakim celu kandyduje do sejmu, co chce w Polsce zmienić i jak
            zamierza głosować jako poseł.
          </li>
          <li>
            Lista Społeczna (z definicji, patrz pkt 1–9) nie może narzucać odgórnie kandydatom
            żadnego jednego „programu wyborczego” rozumianego w tradycyjny sposób. Programem Listy
            Społecznej jest to, co de facto ODRÓŻNIA ją od wszystkich innych partii, a więc odebranie
            władzy (i pieniędzy) partiom i{" "}
            <strong>przekazanie władzy suwerenowi (Narodowi) oraz oddanie marnotrawionych pieniędzy
            publicznych obywatelom</strong> — bo to warunek niezbędny do dokonania w Polsce
            JAKICHKOLWIEK potrzebnych i pro-obywatelskich zmian.
          </li>
          <li>
            Wszystkim wyborcom powinno zależeć na wybraniu do sejmu jak najlepszych,
            najszlachetniejszych, najmądrzejszych i niezależnych ludzi, nieuwikłanych w partyjne i
            polityczne zależności — i w takim celu powstaje LISTA SPOŁECZNA.
          </li>
        </ol>

        <aside className="mt-8 rounded-xl border border-[var(--color-border)] bg-[var(--color-muted)]/40 p-4 text-sm leading-relaxed text-[var(--color-muted-foreground)]">
          <strong className="font-semibold text-[var(--color-foreground)]">Materiał uzupełniający:</strong>{" "}
          oryginalna wersja tej strony zawierała osadzoną prezentację (Google Slides). W tej wersji
          serwisu prezentacja nie jest osadzana — najważniejsze zasady zostały zebrane powyżej w
          formie tekstowej.
        </aside>

        <h2 className="mt-12 font-display text-2xl font-semibold tracking-tight">
          Czas się zjednoczyć!
        </h2>
        <p className="mt-3 text-[15px] leading-relaxed">
          „Dziel i rządź!” — wg tej zasady działają wszystkie partie polityczne i cała obecna klasa
          polityczna. Siłą obecnego systemu jest słabość PODZIELONEGO społeczeństwa.{" "}
          <strong>Czas się zjednoczyć — bo to jedyna droga do zmiany tej chorej rzeczywistości.</strong>{" "}
          Albo razem zrealizujemy choć jeden wspólny cel, choć jeden fundamentalny postulat — albo nikt
          z nas osobno nie zrealizuje żadnego swojego celu czy postulatu.
        </p>
        <p className="mt-3 text-[15px] leading-relaxed">
          Temu ma służyć ta strona, która pozwoli nam wszystkim połączyć siły, uzgodnić to, co dla nas
          wszystkich oczywiste, że musi się w Polsce zmienić, i wybrać spośród nas ludzi godnych
          zaufania, którzy będą nas reprezentować. Wrogowie zawsze szukają różnic, żeby nas podzielić —
          szukajmy tego, co nas łączy, i wspólnego interesu w naprawie naszego państwa.
        </p>

        <h2 className="mt-12 font-display text-2xl font-semibold tracking-tight">Co możesz zrobić?</h2>
        <h3 className="mt-6 font-display text-xl font-semibold tracking-tight">
          Przede wszystkim zarejestruj się i „podaj dalej”
        </h3>
        <p className="mt-3 text-[15px] leading-relaxed">
          Rejestracja jest konieczna, żeby móc <strong>głosować</strong> na postulaty i reprezentantów
          (oraz zarządzać swoimi głosami). Jest również potrzebna, żebyśmy nie stracili ze sobą
          kontaktu w razie potrzeby — własny kanał informacyjny, niezależny od mediów, przez który w
          nagłych przypadkach można dotrzeć z ważną informacją do wszystkich zainteresowanych. To, co
          każdy z nas może zrobić, to zarejestrować się, wyrażać poparcie dla wybranych postulatów i
          reprezentantów oraz przekazać dalej informację o tej społecznej inicjatywie — mówić o niej
          otwarcie i zabiegać o poparcie dla postulatów oraz ludzi, których uważamy za godnych
          zaufania, podając bezpośrednie linki do konkretnych postulatów lub reprezentantów.
        </p>

        <h3 className="mt-8 font-display text-xl font-semibold tracking-tight">Rejestracja</h3>
        <p className="mt-3 text-[15px] leading-relaxed">
          W tym serwisie zakładasz konto poprzez formularz rejestracyjny, podając adres e-mail (nie
          będzie on widoczny dla innych użytkowników), wyświetlaną nazwę użytkownika (preferowane
          imię i nazwisko, choć dopuszczalna jest też inna nazwa) oraz hasło. Bez konta możesz
          przeglądać publiczne treści serwisu; konto jest potrzebne, aby głosować, dodawać treści i
          korzystać z czatów.
        </p>

        <h3 className="mt-8 font-display text-xl font-semibold tracking-tight">Głosowanie</h3>
        <p className="mt-3 text-[15px] leading-relaxed">
          Głosowanie trwa cały czas, a swoje oddane głosy można anulować lub zmieniać. Liczby głosów
          są wyrazem naszego BIEŻĄCEGO poparcia dla postulatów oraz zaufania (lub sprzeciwu) wobec
          naszych reprezentantów.
        </p>
        <ul className="mt-3 list-disc space-y-2 pl-6 text-[15px] leading-relaxed">
          <li>
            Jeśli jakiś postulat uznajesz za słuszny — wyraź swoje poparcie. Szukamy takich
            podstawowych postulatów zmian, które wszyscy będziemy uważać za oczywiste i konieczne.
            Ponowne kliknięcie anuluje poparcie.
          </li>
          <li>
            Jeśli ufasz jakiemuś reprezentantowi — wyraź swoje zaufanie. Szukamy ludzi uczciwych i
            najbardziej godnych zaufania, dla których priorytetem będzie realizacja naszych wspólnych
            głównych postulatów — a nie osobiste ambicje polityczne. Chodzi o ludzi, którzy nas NIE
            ZAWIODĄ, jeśli się do czegoś zobowiążą.
          </li>
          <li>
            Jeśli jakiś reprezentant budzi Twój sprzeciw albo nie jesteś w stanie mu zaufać — wyraź to
            głosem nieufności. Głosy sprzeciwu mają charakter informacyjny i honorowy.
          </li>
          <li>
            Jeśli nie znasz jakiegoś reprezentanta albo jest on dla Ciebie neutralny — to NIE GŁOSUJ
            w ogóle. Głosujemy tylko na ludzi, których znamy (kojarzymy) i którym ufamy — lub których
            uważamy za niegodnych zaufania, bo mamy do tego powód.
          </li>
          <li>
            Każdy głos możesz oznaczyć jako publiczny albo prywatny — domyślnie głosy są prywatne.
          </li>
          <li>
            Ze względów bezpieczeństwa własny głos zmienisz ponownie dopiero po 30 sekundach. Te
            ograniczenia czasowe mają wyeliminować sabotaż i głosowanie „dla zabawy” — traktujemy
            siebie i to narzędzie poważnie.
          </li>
        </ul>

        <h2 className="mt-12 font-display text-2xl font-semibold tracking-tight">Co więcej możesz zrobić?</h2>
        <p className="mt-3 text-[15px] leading-relaxed">
          Pomóż znaleźć i zjednoczyć tu dobrych, uczciwych ludzi godnych zaufania oraz szukaj
          porozumienia i zrozumienia między ludźmi co do postulatów i kierunku fundamentalnych zmian
          w naszym kraju. <strong>Szukaj tego, co łączy ludzi! Szukaj wspólnych celów!</strong>
        </p>

        <h3 className="mt-8 font-display text-xl font-semibold tracking-tight">
          Działasz społecznie? Pokaż się nam jako reprezentant godny zaufania!
        </h3>
        <p className="mt-3 text-[15px] leading-relaxed">
          Ta strona ma nie tylko jednoczyć ludzi wokół koniecznych, fundamentalnych zmian systemowych,
          ale również jednoczyć wysiłki osób i środowisk, które już dziś działają społecznie na własną
          rękę. Gdzie szukać liderów i reprezentantów społeczeństwa, jeśli nie wśród ludzi, którzy już
          dowiedli swoich czystych serc i szczerych intencji w działaniu? Albo znajdziemy wśród siebie
          ludzi prawdziwie godnych zaufania — albo na to miejsce wejdą inni, niekoniecznie
          najwłaściwsi. Stąd apel: DAJCIE O SOBIE ZNAĆ i zaproponujcie siebie jako naszych
          reprezentantów.
        </p>

        <h3 className="mt-8 font-display text-xl font-semibold tracking-tight">
          Zasady dodawania reprezentantów
        </h3>
        <p className="mt-3 text-[15px] leading-relaxed">
          <strong>Jeśli popierasz tę inicjatywę i chcesz ją reprezentować, propagować lub się w nią
          zaangażować — dodaj SIEBIE do listy reprezentantów.</strong> Zasadniczo reprezentanci powinni
          sami siebie dodawać: najpierw zalogować się / zarejestrować, a potem dodać swoją osobę jako
          reprezentanta. Dopuszczalne jest również dodawanie reprezentantów „z polecenia”, za ich
          zgodą — w tym celu skontaktuj się z administratorem. Podsumowując: każdy użytkownik, który
          występuje pod własnym nazwiskiem, może zaproponować siebie jako reprezentanta oraz zapraszać
          godne zaufania osoby do reprezentowania tej inicjatywy.
        </p>
        <p className="mt-3 text-[15px] leading-relaxed">
          Dodając reprezentanta, uwzględnij wszystkie pola: <strong>imię, nazwisko, zdjęcie twarzy
          oraz krótki opis, kim jest ta osoba</strong>. Ponadto w polu „Pełny opis” warto wpisać więcej
          informacji: linki do materiałów prezentujących reprezentanta, linki do jego stron autorskich
          lub blogów, informacje kontaktowe, przynależność do organizacji czy środowisk, z którymi jest
          związany, i inne informacje pozwalające go poznać. Dodawanie reprezentantów ma ograniczenie
          czasowe: <strong>każdy może dodać tylko jednego reprezentanta na dobę, nie wcześniej niż 24h
          po pierwszym logowaniu na stronie</strong>.
        </p>

        <h3 className="mt-8 font-display text-xl font-semibold tracking-tight">Lista reprezentantów</h3>
        <p className="mt-3 text-[15px] leading-relaxed">
          Szukamy ludzi uczciwych i najbardziej godnych zaufania, którzy nas nie zawiodą, jeśli się do
          czegoś zobowiążą. Lista reprezentantów jest domyślnie posortowana wg ilości głosów zaufania —
          można ją posortować w inny sposób. Kolumna „poparcie” z liczbą procentową to stosunek
          głosów zaufania do wszystkich głosów oddanych na danego reprezentanta.
        </p>

        <h3 className="mt-8 font-display text-xl font-semibold tracking-tight">
          Zasady dodawania postulatów
        </h3>
        <p className="mt-3 text-[15px] leading-relaxed">
          Postulat powinien być zredagowany w jak najbardziej czytelny i klarowny, jednoznaczny
          sposób. Należy go dobrze przemyśleć i przygotować przed dodaniem, ponieważ celowo{" "}
          <strong>nie ma możliwości edycji i poprawiania postulatu po dodaniu</strong> (można to zrobić
          tylko z poziomu administratora). Dodawanie postulatów ma ograniczenie czasowe:{" "}
          <strong>każdy może dodać tylko jeden postulat na dobę, nie wcześniej niż 24h po pierwszym
          logowaniu na stronie</strong>. Postulaty dodajemy anonimowo — ważna jest treść postulatu,
          która ma jednoczyć ludzi myślących podobnie, a nie to, że jest to „mój” postulat. Dlatego
          informacja o tym, kto dodał dany postulat, nie jest wyświetlana publicznie, i w treści
          postulatu też nie powinna się pojawić.
        </p>

        <h3 className="mt-8 font-display text-xl font-semibold tracking-tight">Lista postulatów</h3>
        <p className="mt-3 text-[15px] leading-relaxed">
          Lista postulatów jest domyślnie posortowana wg ilości głosów poparcia. Aby lista nie rozrosła
          się do absurdalnych rozmiarów, może być czasem czyszczona przez administratorów „od dołu” —
          kasowane mogą być postulaty z dołu listy, z najmniejszym poparciem. Szukamy takich
          podstawowych postulatów zmian, które wszyscy będziemy uważać za oczywiste i konieczne; dla
          przykładu, jeśli ktoś postuluje obniżkę podatku dochodowego dla najbiedniejszych, a ktoś inny
          obniżkę podatku VAT, to obaj postulują konieczność obniżki podatków — i to jest główny
          kierunek zmian, który ich łączy.
        </p>

        <h3 className="mt-8 font-display text-xl font-semibold tracking-tight">
          Jawność i przejrzystość tej strony!
        </h3>
        <p className="mt-3 text-[15px] leading-relaxed">
          Jawność i transparentność działań dotyczących sfery publicznej jest rzeczą naturalną dla
          każdego uczciwego człowieka — i to samo dotyczy tej strony jako naszej wspólnej sprawy.
          Działania podejmowane publicznie w serwisie są widoczne w zakresie, w jakim ustawisz ich
          jawność: głosy możesz oznaczać jako publiczne lub prywatne, a autor postulatu nie jest
          publicznie ujawniany. Jawność działań publicznych jest też potrzebna, aby możliwe było
          wykrycie ewentualnych wrogich działań, np. zbiorowego ataku czy sabotażu strony poprzez
          rejestrację fikcyjnych kont użytkowników.
        </p>

        <h3 className="mt-8 font-display text-xl font-semibold tracking-tight">
          BARDZO WAŻNE – ostateczna instancja:
        </h3>
        <p className="mt-3 text-[15px] leading-relaxed">
          Jako pomysłodawca i inicjator tej strony czuję się odpowiedzialny za stanie na straży przed
          sabotażem i próbami rozbicia czy ośmieszenia tej inicjatywy — dlatego ZASTRZEGAM SOBIE prawo
          do pełnego administrowania w wyjątkowych sytuacjach (edytowania, a nawet usuwania) treściami
          dodawanymi na tej stronie przez użytkowników w celu ochrony tej inicjatywy przed wszelką
          dywersją i destrukcyjną działalnością. W szczególności kasowane będą wszelkie postulaty
          oznaczające zwiększanie tzw. wydatków publicznych, czyli zwiększanie łącznych obciążeń dla
          podatników. Podobnie niedopuszczalne jest, żeby pojawiła się tu propozycja skompromitowanego
          reprezentanta, uwikłanego w obecne struktury władzy (parlamentu, rządu czy administracji
          państwowej).
        </p>
        <p className="mt-3 text-[15px] leading-relaxed">
          Wszystkie takie działania będą jawne — pozostanie po nich informacja o tym, co ewentualnie
          zostało usunięte i dlaczego. Zastrzegam sobie też prawo powierzenia tej kompetencji
          wybranym osobom, do których będę miał pełne zaufanie — i również będzie to jawne.
        </p>
        <p className="mt-6 text-[15px] leading-relaxed">
          <strong>Konrad Daniel (PodziemnaTV)</strong>
        </p>
      </article>
    </div>
  );
}
