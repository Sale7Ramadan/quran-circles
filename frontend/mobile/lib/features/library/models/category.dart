class LibraryCategory {
  const LibraryCategory(this.id, this.name, this.description, this.hasImage);
  final bool hasImage;
  final String id;
  final String name;
  final String? description;
  factory LibraryCategory.fromJson(Map<String, dynamic> data) =>
      LibraryCategory(
        data['id'] as String,
        data['name'] as String,
        data['description'] as String?,
        data['hasImage'] == true,
      );
}
