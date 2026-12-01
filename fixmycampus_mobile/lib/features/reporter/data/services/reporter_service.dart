import 'dart:typed_data';

import 'package:dio/dio.dart';

import '../../../../core/constants/api_endpoints.dart';
import '../../../../shared/models/common_models.dart';
import '../models/reporter_ticket_models.dart';

class ReporterService {
  const ReporterService(this._dio);
  final Dio _dio;

  Future<ReporterDashboardData> getDashboard() async {
    final response = await _dio.get(ApiEndpoints.reporterDashboard);
    return ReporterDashboardData.fromJson(
      response.data as Map<String, dynamic>,
    );
  }

  Future<List<ReporterTicket>> getMyTickets({int page = 1}) async {
    final response = await _dio.get(
      ApiEndpoints.myTickets,
      queryParameters: {'page': page, 'pageSize': 20},
    );
    return _items(response.data)
        .map(ReporterTicket.fromJson)
        .toList(growable: false);
  }

  Future<List<CampusOption>> getCampuses() async {
    final response = await _dio.get(
      ApiEndpoints.campuses,
      queryParameters: const {'page': 1, 'pageSize': 100},
    );
    return _items(response.data)
        .map(CampusOption.fromJson)
        .where((campus) => campus.isActive)
        .toList(growable: false);
  }

  Future<List<BuildingOption>> getBuildings(String campusId) async {
    final response = await _dio.get(
      ApiEndpoints.buildings,
      queryParameters: {'campusId': campusId, 'page': 1, 'pageSize': 100},
    );
    return _items(response.data)
        .map(BuildingOption.fromJson)
        .where((building) => building.isActive)
        .toList(growable: false);
  }

  Future<List<CategoryOption>> getCategories() async {
    final response = await _dio.get(
      ApiEndpoints.categories,
      queryParameters: const {'page': 1, 'pageSize': 100},
    );
    return _items(response.data)
        .map(CategoryOption.fromJson)
        .where((category) => category.isActive)
        .toList(growable: false);
  }

  Future<TicketDetails> getTicket(String id) async {
    final response = await _dio.get(ApiEndpoints.ticket(id));
    return TicketDetails.fromJson(response.data as Map<String, dynamic>);
  }

  Future<String> createTicket(CreateTicketRequest request) async {
    final response = await _dio.post('/tickets', data: request.toJson());
    return (response.data as Map<String, dynamic>)['id'] as String;
  }

  Future<TicketAttachment> uploadAttachment(
    String ticketId,
    Uint8List bytes, {
    required String fileName,
    required String contentType,
  }) async {
    final response = await _dio.post(
      ApiEndpoints.ticketAttachments(ticketId),
      data: FormData.fromMap({
        'file': MultipartFile.fromBytes(
          bytes,
          filename: fileName,
          contentType: DioMediaType.parse(contentType),
        ),
      }),
    );
    return TicketAttachment.fromJson(response.data as Map<String, dynamic>);
  }

  Future<List<TicketAttachment>> getAttachments(String ticketId) async {
    final response = await _dio.get(ApiEndpoints.ticketAttachments(ticketId));
    return (response.data as List<dynamic>)
        .map((item) => TicketAttachment.fromJson(item as Map<String, dynamic>))
        .toList(growable: false);
  }

  Future<List<TicketHistoryItem>> getHistory(String ticketId) async {
    final response = await _dio.get(ApiEndpoints.ticketHistory(ticketId));
    return (response.data as List<dynamic>)
        .map((item) => TicketHistoryItem.fromJson(item as Map<String, dynamic>))
        .toList(growable: false);
  }

  Future<List<TicketComment>> getComments(String ticketId) async {
    final response = await _dio.get(ApiEndpoints.ticketComments(ticketId));
    return (response.data as List<dynamic>)
        .map((item) => TicketComment.fromJson(item as Map<String, dynamic>))
        .toList(growable: false);
  }

  Future<void> addPublicComment(String ticketId, String content) async {
    await _dio.post(
      ApiEndpoints.ticketComments(ticketId),
      data: {'content': content, 'visibility': 'Public'},
    );
  }

  Future<void> requestReopen(String ticketId, String reason) async {
    await _dio.post(
      ApiEndpoints.ticketReopenRequest(ticketId),
      data: {'reason': reason},
    );
  }

  List<Map<String, dynamic>> _items(Object? response) {
    if (response is! Map<String, dynamic> || response['items'] is! List) {
      throw const FormatException('Unexpected paginated API response.');
    }
    return (response['items'] as List<dynamic>).cast<Map<String, dynamic>>();
  }
}
