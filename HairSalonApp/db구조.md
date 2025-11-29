# **✂️ 미용실 예약 관리 시스템 (HSM) DB 스키마 요약**

본 문서는 Entity Framework Core (EF Core) ORM 기반 개발을 위해 설계된 5개 테이블의 구조를 요약합니다. 테이블 간의 관계(RDBMS의 JOIN 필수 조건)와 핵심 제약 조건이 명시되어 있습니다.

## **1\. 핵심 테이블 (3개)**

시스템의 주체(고객, 디자이너) 및 주 기능(예약)을 담고 있는 필수 테이블입니다.

### **1.1. hairdesigner (헤어 디자이너 정보)**

| 컬럼명 | 데이터 타입 | 제약 조건 | 역할 |
| :---- | :---- | :---- | :---- |
| **DesignerId** | INT | PK, AUTO\_INCREMENT | 디자이너 고유 식별자 |
| **Name** | VARCHAR(50) | NOT NULL | 이름 |
| **Position** | VARCHAR(30) | NOT NULL | 직급 (원장, 실장 등) |
| **AvailableServices** | VARCHAR(255) | \- | (참고용) 가능한 시술 목록 (콤마 구분) |

### **1.2. customer (고객 정보)**

| 컬럼명 | 데이터 타입 | 제약 조건 | 역할 |
| :---- | :---- | :---- | :---- |
| **CustomerId** | INT | PK, AUTO\_INCREMENT | 고객 고유 식별자 |
| **Name** | VARCHAR(50) | NOT NULL | 고객명 |
| **Phone** | VARCHAR(20) | UNIQUE, NOT NULL | 전화번호 (고유 식별자 역할) |
| **RegisteredDate** | DATETIME | DEFAULT CURRENT\_TIMESTAMP | 가입일 |
| **Point** | INT | DEFAULT 0 | 고객 포인트 |

### **1.3. hairreservation (예약 정보 \- 핵심 관계 테이블)**

이 테이블은 Designer와 Customer 테이블을 참조하는 **JOIN의 핵심**입니다.

| 컬럼명 | 데이터 타입 | 제약 조건 | 역할 |
| :---- | :---- | :---- | :---- |
| **ReservationId** | INT | PK, AUTO\_INCREMENT | 예약 고유 식별자 |
| **CustomerId** | INT | FK (Customer) | 예약 고객 ID |
| **DesignerId** | INT | FK (HairDesigner) | 담당 디자이너 ID |
| **ReservationDate** | DATETIME | NOT NULL | 예약 날짜 및 시간 |
| **StyleMemo** | VARCHAR(255) | \- | 시술 내용 |
| **Cost** | DECIMAL(10, 0\) | NOT NULL | 시술 비용 |
| **Status** | VARCHAR(20) | DEFAULT 'Booked' | 예약 상태 (Booked, Done, Cancelled) |

## **2\. 보조 테이블 (2개)**

디자이너별 시술 가격 책정 및 예약 데이터 생성의 정확성을 보장하기 위해 사용됩니다.

### **2.1. servicemenu (시술 메뉴 목록)**

| 컬럼명 | 데이터 타입 | 제약 조건 | 역할 |
| :---- | :---- | :---- | :---- |
| **ServiceId** | INT | PK | 시술 메뉴 고유 ID |
| **ServiceName** | VARCHAR(50) | UNIQUE, NOT NULL | 시술 메뉴 이름 |
| **BasePrice** | DECIMAL(10, 0\) | NOT NULL | 시술 기본 가격 |

### **2.2. designerservice (디자이너별 시술 가격 및 가능 여부 \- N:M 연결)**

이 테이블은 HairDesigner와 ServiceMenu 테이블 간의 다대다 관계를 해소합니다.

| 컬럼명 | 데이터 타입 | 제약 조건 | 역할 |
| :---- | :---- | :---- | :---- |
| **DesignerId** | INT | FK, PK (복합 키) | 디자이너 ID |
| **ServiceId** | INT | FK, PK (복합 키) | 시술 ID |
| **Price** | DECIMAL(10, 0\) | NOT NULL | **해당 디자이너의 특정 시술 가격** |

