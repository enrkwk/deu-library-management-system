using LibrarySupport.Core.Models;

namespace LibrarySupport.Data.Demo;

/// <summary>데모 모드 샘플 데이터. 모두 지어낸 값입니다.</summary>
public static class DemoData
{
    public static void Seed(InMemoryLibraryStore store, DateTime today)
    {
        ArgumentNullException.ThrowIfNull(store);

        (string Isbn, string Title, string Author, string Pbl, int Price, string Explain)[] books =
        [
            ("9790000000011", "C# 프로그래밍 입문", "김하늘", "가람출판", 28000, "C# 언어의 기초 문법부터 객체지향까지 예제로 익히는 입문서."),
            ("9790000000028", "데이터베이스 개론", "이도윤", "새빛북스", 32000, "관계형 모델, SQL, 정규화, 트랜잭션을 다룬 대학 교재."),
            ("9790000000035", "알고리즘 기초", "박서준", "가람출판", 30000, "정렬, 탐색, 그래프, 동적 계획법의 핵심 아이디어."),
            ("9790000000042", "운영체제의 이해", "최지우", "한빛나래", 34000, "프로세스, 메모리, 파일 시스템의 동작 원리."),
            ("9790000000059", "자료구조와 C", "정민재", "새빛북스", 27000, "배열, 연결 리스트, 트리, 해시를 C로 구현."),
            ("9790000000066", "네트워크 기초", "한유진", "한빛나래", 26000, "OSI 7계층과 TCP/IP를 그림으로 설명."),
            ("9790000000073", "소프트웨어 공학", "오세훈", "가람출판", 31000, "요구사항 분석부터 테스트, 유지보수까지."),
            ("9790000000080", "인공지능 첫걸음", "윤하린", "미래지식", 29000, "머신러닝과 딥러닝의 기본 개념을 쉽게 소개."),
            ("9790000000097", "웹 개발 실전", "강태오", "미래지식", 33000, "HTML, CSS, JavaScript로 만드는 반응형 웹."),
            ("9790000000103", "한국 근현대사 강의", "서지안", "푸른역사관", 24000, "개항부터 현대까지 한국사의 흐름."),
            ("9790000000110", "경제학 원론", "임도현", "푸른역사관", 35000, "미시·거시 경제학의 기본 원리."),
            ("9790000000127", "작은 정원 가꾸기", "백수아", "초록씨앗", 18000, "베란다와 마당에서 시작하는 정원 생활."),
        ];
        foreach (var b in books)
        {
            store.Add(new Book
            {
                BookIsbn = b.Isbn, BookTitle = b.Title, BookAuthor = b.Author, BookPbl = b.Pbl,
                BookPrice = b.Price, BookLink = string.Empty, BookImg = string.Empty, BookExplain = b.Explain,
            });
        }

        (string Phone, string Name, string Birth, int Gender, string Mail, int Status)[] users =
        [
            ("010-1000-0001", "김민준", "2001-03-15", Core.Models.Gender.Male, "minjun@example.com", UserStatus.Active),
            ("010-1000-0002", "이서연", "2002-07-22", Core.Models.Gender.Female, "seoyeon@example.com", UserStatus.Active),
            ("010-1000-0003", "박지호", "2000-11-02", Core.Models.Gender.Male, "jiho@example.com", UserStatus.Active),
            ("010-1000-0004", "최하은", "2003-01-30", Core.Models.Gender.Female, "haeun@example.com", UserStatus.Active),
            ("010-1000-0005", "정우진", "1999-05-09", Core.Models.Gender.Male, "woojin@example.com", UserStatus.Withdrawn),
            ("010-1000-0006", "한소율", "2004-09-18", Core.Models.Gender.Female, "soyul@example.com", UserStatus.Active),
        ];
        foreach (var u in users)
        {
            store.Add(new User
            {
                UserPhone = u.Phone, UserName = u.Name, UserBirthdate = u.Birth, UserGender = u.Gender,
                UserMail = u.Mail, UserImage = string.Empty, UserWithDr = u.Status,
            });
        }

        (int Seq, string Isbn, string Phone, int Status, int RentedDaysAgo, int DueInDays)[] rentals =
        [
            (1, "9790000000011", "010-1000-0001", RentalStatus.Returned, 40, -26),
            (2, "9790000000028", "010-1000-0001", RentalStatus.Rented, 5, 9),
            (3, "9790000000035", "010-1000-0002", RentalStatus.Rented, 20, -6),
            (4, "9790000000080", "010-1000-0003", RentalStatus.Rented, 13, 1),
            (5, "9790000000097", "010-1000-0004", RentalStatus.Rented, 2, 12),
            (6, "9790000000042", "010-1000-0002", RentalStatus.Rented, 16, -2),
        ];
        foreach (var r in rentals)
        {
            store.Add(new Rental
            {
                RentalSeq = r.Seq, BookIsbn = r.Isbn, UserPhone = r.Phone, RentalStatus = r.Status,
                RentalDate = today.AddDays(-r.RentedDaysAgo), RentalReturnDate = today.AddDays(r.DueInDays),
            });
        }
    }
}
