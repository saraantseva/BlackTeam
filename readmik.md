# Структура данного шедевра

## DAL/

```
DAL/
├── Abstractions/
│   ├── Services/
│   │   ├── IRandomProvider.cs                   # генератор для перетасовки колод
│   │   └── ITableLockService.cs                 # низкоуровневый захват/освобождение лока
│   ├── IGameTableRepository.cs                  
│   ├── IPlayerRepository.cs                     
│   └── IUnitOfWork.cs                           
├── Entities/                                    # только сохраняемые в БД
│   ├── GameTable.cs                             # конкретные столы, у нас хранятся в бд 
│   │                                              потому что новые создавать нельзя
│   ├── Player.cs                                
│   └── TableConfiguration.cs                    # правила, включая размер ставок
├── Persistence/
│   ├── Configurations/                          # конфигурации для ефкор
│   │   ├── GameTableConfiguration.cs            
│   │   ├── PlayerConfiguration.cs               
│   │   └── TableConfigurationConfiguration.cs   
│   ├── Seed/                                    # первое заполнение базы
│   │   └── DatabaseSeeder.cs                    
│   ├── BlackjackDbContext.cs                    
│   └── UnitOfWork.cs                            
├── Repositories/
│   ├── GameTableRepository.cs                   
│   └── PlayerRepository.cs                      
├── Services/
│   ├── InMemoryLockService.cs                   # реализация ITableLockService
│   └── RandomProvider.cs                        
└── DependencyInjection.cs                       
```

## BLL/

```
BLL/
├── Abstractions/
│   ├── Commands/
│   │   └── ITableCommands.cs                    
│   │       ├── ITableCommand                    # команды которым нужен только TableID
│   │       ├── ITableRoundCommand               # TableID + RoundID + IRequest
│   │       └── IPlayerTurnCommand               # всё предыдущее + PlayerId + HandId
│   ├── Messaging/
│   │   └── IRealtimeNotifier.cs                 # контракт отправки событий на клиент
│   └── Services/
│       ├── IClock.cs                            # часики
│       ├── ILobbyBuilder.cs                     # сборка LobbyTableDto для лобби
│       ├── ITableBroadcaster.cs                 # рассылка состояния стола и лобби
│       ├── ITableRoundRunner.cs                 # общий раннер для действий раунда и ходов игрока
│       ├── ITableSessionStore.cs                # хранение сессии
│       ├── ITableStateBuilder.cs                # сборка TableStateDto
│       └── ITableTransactionExecutor.cs         # транзакция БД + снапшот сессии + ретраи
├── Behaviors/                                   # цепочка обязанностей для команд (медиатр)
│   └── TableLockBehavior.cs                     # автоматически захватывает и освобождает 
│                                                  RoundLockService для ITableCommand
├── Commands/                                    # команды + их обработчики
│   ├── AuthCommands/ 
│   │   ├── LoginCommand.cs                      
│   │   └── RegisterCommand.cs                  
│   ├── PlayerTurnCommands/                      # команды хода игрока
│   │   │                                          выполняются через ITableRoundRunner
│   │   ├── DoubleCommand.cs                     # удвоить ставку
│   │   ├── HitCommand.cs                        # добрать карту
│   │   ├── SplitCommand.cs                      # разделить руку если одинаковые карты
│   │   ├── StandCommand.cs                      # передать ход дальше / воздержаться
│   │   └── SurrenderCommand.cs                  # сдаться
│   ├── TableCommands/                           # реализуют ITableCommand
│   │   ├── DisconnectFromTableCommand.cs        # обрыв связи
│   │   ├── JoinTableCommand.cs                  #
│   │   ├── LeaveTableCommand.cs                 # ливнул
│   │   ├── ProcessTableTimeoutsCommand.cs       # высаживает disconnected-игроков,
│   │   │                                          auto-pass за "уснувшего" игрока,
│   │   │                                          собирает ставки через отведённое время
│   │   └── StartRoundCommand.cs                 
│   └── TableRoundCommands/                      # выполняются через ITableRoundRunner
│       ├── CancelRoundCommand.cs                
│       └── PlaceBetCommand.cs                   
├── Entities/
│   ├── Bet.cs                                   
│   ├── Card.cs                                  
│   ├── GameRound.cs                             # состояние, правила и логика текущего раунда
│   ├── Hand.cs                                  # привязка к игроку, HandStatus,
│   │                                              текущие карты в руке и ставки
│   ├── HandScore.cs                             # подсчёт очков руки, мягкого туза и блэкджека
│   ├── PlayerWallet.cs                          # value object для безопасных операций с балансом
│   ├── Shoe.cs                                  # шуз - неск. колод из которых тянутся карты
│   ├── TableInfo.cs                             # доменная модель стола (активность, создание шуза)
│   ├── TableRules.cs                            # доменные правила стола и проверка лимитов
│   └── TableSeat.cs                             # привязка к игроку, столу, SeatStatus
├── Enums/
│   ├── BetStatus.cs                             
│   ├── BetType.cs                               
│   ├── HandStatus.cs                            
│   ├── Rank.cs                                  # достоинство карты (A,2,3..,K)
│   ├── RoundStatus.cs                           
│   ├── SeatStatus.cs                            
│   └── Suit.cs                                  # масть
├── Options/
│   └── TableTimeoutOptions.cs                   # настройки таймаутов стола из конфига
├── Queries/                                     # запросы, что сказать...
│   ├── AuthenticatePlayerQuery.cs               
│   ├── GetBalanceQuery.cs                       
│   ├── GetLobbyQuery.cs                         
│   ├── GetPlayersQuery.cs                       
│   ├── GetRoundHistoryQuery.cs                  
│   └── GetTableStateQuery.cs                    
├── Services/
│   ├── Game/
│   │   ├── PlayerWalletService.cs               # списание ставок и начисление выплат в БД
│   │   ├── RoundOrchestrator.cs                 # доигрывание дилера, выплаты, запись в историю
│   │   ├── SettlementService.cs                 # начисляет итоговые выплаты победителям 
│   │   ├── ShoeService.cs                       # возвращает текущий шуз стола или создаёт новый/
│   │   │                                          перетасовывает при 75% выработки
│   │   ├── TableBroadcaster.cs                  # : ITableBroadcaster, рассылка стола и лобби
│   │   ├── TableManager.cs                      # посадка, высадка и откат входа игроков,
│   │   │                                          перевод в Disconnected, снимки мест
│   │   ├── TablePresenceService.cs              # выход/удаление игроков с возвратом ставок
│   │   ├── TableRoundRunner.cs                  # : ITableRoundRunner, снапшот, транзакция БД,
│   │   │                                          доигрывание дилера и рассылка после коммита
│   │   └── TableTimeoutService.cs               # обработка таймаутов отключения, ставок и ходов
│   ├── Mapping/
│   │   ├── DalTableMapper.cs                    # маппинг DAL-сущностей стола в TableInfo/TableRules
│   │   ├── GameStateMapper.cs                   # переводит доменные объекты в TableStateDto
│   │   ├── LobbyBuilder.cs                      # : ILobbyBuilder, сборка списка столов для лобби
│   │   └── TableStateBuilder.cs                 # берёт сидящих игроков, догружает их 
│   │                                              имена/балансы из БД и передаёт в маппер
│   ├── Session/
│   │   ├── InMemoryTableSessionStore.cs         # словарь всех активных TableSession
│   │   ├── RoundLockService.cs                  # обёртка над ITableLockService (лок через await using)
│   │   ├── TableSession.cs                      # in-memory состояние одного стола
│   │   └── TableTransactionExecutor.cs          # : ITableTransactionExecutor, транзакции + снапшот
│   ├── PasswordHasher.cs                        
│   └── SystemClock.cs                           # реализация IClock
├── States/
│   ├── BettingState.cs                          # приём ставок
│   ├── CancelledState.cs                        # сост отменённого раунда
│   ├── CompletedState.cs                        # сост завершённого раунда
│   ├── DealerTurnState.cs                       # ход дилера
│   ├── DealingState.cs                          # начальная раздача карт
│   ├── PlayerTurnState.cs                       # ходы игроков
│   ├── RoundState.cs                            # базовый класс
│   ├── RoundStateFactory.cs                     # RoundState по Status
│   ├── SettlingState.cs                         # расчёт результатов
│   └── WaitingState.cs                          # ожидание до запуска
└── DependencyInjection.cs                       
```

## Contracts/

```
Contracts/                                       # ну контракты, хз
├── AuthRequests/                                # входные модели для авторизации
│   ├── LoginRequest.cs                          
│   └── RegisterRequest.cs                       
├── Dtos/
│   ├── LobbyTableDto.cs                         
│   ├── PlayerProfileDto.cs                      
│   └── TableStateDto.cs                         
├── Statuses/                                    # статусы в строки
│   ├── HandStatuses.cs                          
│   ├── RoundStatuses.cs                         
│   └── SeatStatuses.cs                          
├── BlackjackScoreCalculator.cs                  # общий расчёт очков и блэкджека для BLL и UI
├── HubMethods.cs                                # строковые константы для SignalR 
│                                                  между клиентом и сервером
├── IGameClient.cs                               # контракт методов, которые сервер 
│                                                  вызывает на клиенте через SignalR
└── TableRequests.cs                             # входные модели для игровых вызовов в GameHub
```

## UI/

```
UI/
├── Components/
│   ├── BettingPanel.razor                       # панель ставок и запуска нового раунда
│   ├── CardView.razor                           # карты
│   ├── ChipStack.razor                          # стопка фишек с анимацией
│   ├── DealerZone.razor                         # зона дилера: карты, очки, общий банк
│   ├── PlayerSeat.razor                         # место игрока, его руки, фишки и кнопки хода
│   └── ShoeIndicator.razor                      # индикатор оставшихся карт в шузе
├── Layout/
│   └── MainLayout.razor                         # в хедере игрок + его баланс
├── Pages/
│   ├── GameTable.razor                          # сама игра
│   ├── Home.razor                               # регистрация / вход
│   ├── Lobby.razor                              # лобби с доступными столами
│   └── NotFound.razor                          
├── Services/
│   ├── BrowserSessionStorage.cs                 # хранение токена в sessionStorage
│   ├── GameClientService.cs                     # HTTP-авторизация + SignalR-клиент Blazor WASM
│   ├── GameLocalization.cs                      # лучше туда не лезть...
│   ├── GameStateStore.cs                        # хранилище состояния на клиенте
│   └── TableViewHelper.cs                       # раскладка мест по овалу, фишки, баннер победы
├── App.razor                                    
├── Program.cs                                   
└── _Imports.razor                               
```

## UI.Server/

```
UI.Server/
├── Endpoints/
│   └── AuthEndpoints.cs                         # HTTP-эндпоинты /api/auth (register, login, me)
├── Hubs/
│   └── GameHub.cs                               # тот самый gamehub ради которого мы собрались
├── Notifications/
│   └── SignalRRealtimeNotifier.cs               # : IRealtimeNotifier, отправка клиентам
│                                                  через IHubContext<GameHub, IGameClient>
├── Services/
│   ├── IConnectionRegistry.cs                   # контракт учёта SignalR-подключений
│   ├── InMemoryConnectionRegistry.cs            # : IConnectionRegistry, хранит связь 
│   │                                              ConnectionId ↔ (PlayerId, TableId)
│   ├── RoundSessionMonitorService.cs            # фоновый BackgroundService, каждые 2 секунды  
│   │                                              проверяющий активные столы
│   └── SessionTokenService.cs                   # выпуск и проверка токенов сессии
└── Program.cs                                   
```